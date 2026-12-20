using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Logic.Patches.Player;
using CrownCheatV2.Core;

namespace CrownCheatV2.Settings
{
    public static class CheatSettings
    {
        // ==========================================
        // СНИМОК НАСТРОЕК
        // ==========================================

        private sealed class SettingsSnapshot
        {
            public readonly Dictionary<string, string>
                Values;

            public readonly Dictionary<string, bool>
                BooleanValues;

            public readonly Dictionary<string, int>
                IntegerValues;

            public SettingsSnapshot(
                Dictionary<string, string> values)
            {
                Values = values;

                BooleanValues =
                    new Dictionary<string, bool>(
                        StringComparer.Ordinal);

                IntegerValues =
                    new Dictionary<string, int>(
                        StringComparer.Ordinal);

                // Преобразуем настройки только
                // при создании нового снимка.
                //
                // После публикации словари
                // больше не изменяются.

                foreach (var pair in Values)
                {
                    if (bool.TryParse(
                            pair.Value,
                            out bool booleanValue))
                    {
                        BooleanValues.Add(
                            pair.Key,
                            booleanValue);
                    }

                    if (int.TryParse(
                            pair.Value,
                            NumberStyles.Integer,
                            CultureInfo.InvariantCulture,
                            out int integerValue))
                    {
                        IntegerValues.Add(
                            pair.Key,
                            integerValue);
                    }
                }
            }
        }

        // ==========================================
        // ВНУТРЕННЕЕ СОСТОЯНИЕ
        // ==========================================

        private static readonly object SyncRoot =
            new object();

        private static volatile SettingsSnapshot _snapshot;

        private static bool _canSave;

        // ==========================================
        // ОТЛОЖЕННОЕ СОХРАНЕНИЕ
        // ==========================================

        private const double SaveDelaySeconds = 0.5;

        private const double RetryDelaySeconds = 5.0;

        private static bool _savePending;

        private static long _nextSaveTimestamp;

        // ==========================================
        // ИНИЦИАЛИЗАЦИЯ
        // ==========================================

        public static void Initialize()
        {
            // После первоначальной загрузки
            // не выполняем блокировку.

            if (_snapshot != null)
                return;

            lock (SyncRoot)
            {
                // Повторная проверка необходима,
                // если другой поток уже успел
                // загрузить настройки.

                if (_snapshot != null)
                    return;

                Dictionary<string, string> settings =
                    CheatRegistry.CreateDefaults();

                bool needsSave = false;

                try
                {
                    bool exists =
                        SettingsStorage.Exists();

                    needsSave = !exists;

                    if (exists)
                    {
                        var loadedSettings =
                            SettingsStorage.Load();

                        foreach (var pair in loadedSettings)
                        {
                            // Не загружаем устаревшие
                            // или неизвестные параметры.

                            if (!CheatRegistry.TryGet(
                                    pair.Key,
                                    out CheatDefinition definition))
                            {
                                needsSave = true;

                                continue;
                            }

                            // Проверяем допустимость
                            // сохранённого значения.

                            string normalized =
                                definition.Normalize(
                                    pair.Value);

                            settings[pair.Key] =
                                normalized;

                            if (normalized != pair.Value)
                            {
                                needsSave = true;
                            }
                        }

                        if (loadedSettings.Count !=
                            settings.Count)
                        {
                            needsSave = true;
                        }
                    }

                    _canSave = true;
                }
                catch (Exception ex)
                {
                    _canSave = false;

                    CheatLogger.Error(
                        "Не удалось загрузить настройки.",
                        ex);
                }

                // Публикуем полностью готовый снимок.

                _snapshot =
                    new SettingsSnapshot(settings);

                if (_canSave)
                {
                    if (needsSave)
                    {
                        _savePending = true;

                        SaveInternal();
                    }

                    CheatLogger.Info(
                        "Настройки загружены.");
                }
            }
        }

        // ==========================================
        // ЧТЕНИЕ ГАЛОЧКИ
        // ==========================================

        public static bool Get(string key)
        {
            Initialize();

            SettingsSnapshot snapshot =
                _snapshot;

            return snapshot.BooleanValues.TryGetValue(
                       key,
                       out bool value) &&
                   value;
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ГАЛОЧКИ
        // ==========================================

        public static void Set(
            string key,
            bool value)
        {
            SetValue(
                key,
                value ? "true" : "false",
                true);
        }

        // ==========================================
        // ЧТЕНИЕ ЧИСЛОВОГО ЗНАЧЕНИЯ
        // ==========================================

        public static int GetInt(
            string key,
            int defaultValue = 0)
        {
            Initialize();

            SettingsSnapshot snapshot =
                _snapshot;

            if (snapshot.IntegerValues.TryGetValue(
                    key,
                    out int value))
            {
                return value;
            }

            return defaultValue;
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ЧИСЛОВОГО ЗНАЧЕНИЯ
        // ==========================================

        public static void SetInt(
            string key,
            int value)
        {
            SetValue(
                key,
                value.ToString(
                    CultureInfo.InvariantCulture),
                false);
        }

        // ==========================================
        // ИЗМЕНЕНИЕ НАСТРОЙКИ
        // ==========================================

        private static void SetValue(
            string key,
            string value,
            bool saveImmediately)
        {
            Initialize();

            lock (SyncRoot)
            {
                if (!CheatRegistry.TryGet(
                        key,
                        out CheatDefinition definition))
                {
                    CheatLogger.Warning(
                        "Неизвестная настройка: " + key);

                    return;
                }

                value =
                    definition.Normalize(value);

                SettingsSnapshot currentSnapshot =
                    _snapshot;

                // Если значение не изменилось,
                // новый снимок не создаём.

                if (currentSnapshot.Values.TryGetValue(
                        key,
                        out string oldValue) &&
                    oldValue == value)
                {
                    return;
                }

                // Создаём копию текущих настроек.
                //
                // Опубликованный снимок никогда
                // не изменяется напрямую.

                Dictionary<string, string> nextSettings =
                    new Dictionary<string, string>(
                        currentSnapshot.Values,
                        StringComparer.Ordinal);

                nextSettings[key] = value;

                // Атомарно заменяем весь снимок.

                _snapshot =
                    new SettingsSnapshot(nextSettings);

                _savePending = true;

                if (saveImmediately)
                {
                    SaveInternal();

                    CheatLogger.Info(
                        "Настройка изменена: " +
                        key + " = " + value);
                }
                else
                {
                    ScheduleSave(
                        SaveDelaySeconds);
                }
            }
        }

        // ==========================================
        // ПЛАНИРОВАНИЕ СОХРАНЕНИЯ
        // ==========================================

        private static void ScheduleSave(
            double delaySeconds)
        {
            _nextSaveTimestamp =
                Stopwatch.GetTimestamp() +
                (long)(delaySeconds *
                       Stopwatch.Frequency);
        }

        // ==========================================
        // ПРОВЕРКА ОТЛОЖЕННОГО СОХРАНЕНИЯ
        // ==========================================

        public static void UpdatePendingSave()
        {
            if (_snapshot == null)
                return;

            lock (SyncRoot)
            {
                if (!_canSave ||
                    !_savePending)
                {
                    return;
                }

                if (Stopwatch.GetTimestamp() <
                    _nextSaveTimestamp)
                {
                    return;
                }

                SaveInternal();
            }
        }

        // ==========================================
        // ПОЛУЧЕНИЕ ТЕКУЩЕЙ КОНФИГУРАЦИИ
        // ==========================================

        internal static Dictionary<string, string>
            GetSnapshot()
        {
            Initialize();

            SettingsSnapshot snapshot =
                _snapshot;

            // Возвращаем независимую копию,
            // чтобы внешние классы не могли
            // изменить внутренний снимок.

            return new Dictionary<string, string>(
                snapshot.Values,
                StringComparer.Ordinal);
        }

        // ==========================================
        // СБРОС ВСЕХ ЧИТОВ
        // ==========================================

        public static bool ResetAll()
        {
            return ApplyConfiguration(null);
        }

        // ==========================================
        // ПРИМЕНЕНИЕ КОНФИГУРАЦИИ
        // ==========================================

        internal static bool ApplyConfiguration(
            IDictionary<string, string> configuration)
        {
            Initialize();

            // Начинаем с полностью ванильной
            // конфигурации.

            Dictionary<string, string> nextSettings =
                CheatRegistry.CreateDefaults();

            if (configuration != null)
            {
                foreach (var pair in configuration)
                {
                    if (!CheatRegistry.TryGet(
                            pair.Key,
                            out CheatDefinition definition))
                    {
                        continue;
                    }

                    nextSettings[pair.Key] =
                        definition.Normalize(
                            pair.Value);
                }
            }

            // Заранее создаём готовый снимок.

            SettingsSnapshot nextSnapshot =
                new SettingsSnapshot(nextSettings);

            // ======================================
            // ОБРАБОТКА ЗАМОРОЗКИ ВОЗРАСТА
            // ======================================

            PlayerAgeBehavior ageBehavior =
                PlayerAgeBehavior.GetCurrent();

            bool oldNoAging =
                Get(PlayerAgeBehavior.NoAgingKey);

            bool newNoAging =
                nextSnapshot.BooleanValues.TryGetValue(
                    PlayerAgeBehavior.NoAgingKey,
                    out bool enabled) &&
                enabled;

            // Перед выключением сохраняем точный
            // замороженный возраст персонажа.

            if (oldNoAging &&
                !newNoAging &&
                ageBehavior != null)
            {
                ageBehavior.RefreshAge();
            }

            // ======================================
            // ЗАМЕНА ВСЕХ НАСТРОЕК
            // ======================================

            lock (SyncRoot)
            {
                // Все настройки становятся
                // доступными одновременно.

                _snapshot = nextSnapshot;

                _savePending = true;
            }

            try
            {
                // Актуализируем состояние заморозки
                // после применения конфигурации.

                if (oldNoAging != newNoAging &&
                    ageBehavior != null)
                {
                    ageBehavior.RefreshAge();
                }

                // При загрузке конфигурации с защитой
                // от болезни учитываем уже начавшуюся
                // смертельную болезнь.

                if (PatchManager.IsPlayerIllnessAvailable &&
                    Get(PlayerIllnessPatch.SettingKey))
                {
                    PlayerIllnessPatch.ClearExistingIllness();
                }
            }
            finally
            {
                // Все настройки записываются
                // одной операцией.

                SaveSettings();
            }

            lock (SyncRoot)
            {
                return !_savePending;
            }
        }

        // ==========================================
        // НЕМЕДЛЕННОЕ СОХРАНЕНИЕ
        // ==========================================

        public static void SaveSettings()
        {
            Initialize();

            lock (SyncRoot)
            {
                if (!_savePending)
                    return;

                SaveInternal();
            }
        }

        // ==========================================
        // ЗАПИСЬ НА ДИСК
        // ==========================================

        private static void SaveInternal()
        {
            if (!_canSave)
                return;

            try
            {
                SettingsSnapshot snapshot =
                    _snapshot;

                SettingsStorage.Save(
                    snapshot.Values);

                _savePending = false;
                _nextSaveTimestamp = 0;

                CheatLogger.Info(
                    "Настройки сохранены.");
            }
            catch (Exception ex)
            {
                _savePending = true;

                ScheduleSave(
                    RetryDelaySeconds);

                CheatLogger.Error(
                    "Не удалось сохранить настройки.",
                    ex);
            }
        }
    }
}