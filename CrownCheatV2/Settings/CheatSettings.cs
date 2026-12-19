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
        private static readonly object SyncRoot = new object();

        private static Dictionary<string, string> _settings =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static bool _initialized;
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
            lock (SyncRoot)
            {
                if (_initialized)
                    return;

                _settings =
                    CheatRegistry.CreateDefaults();

                try
                {
                    bool exists =
                        SettingsStorage.Exists();

                    bool needsSave = !exists;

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

                            _settings[pair.Key] =
                                normalized;

                            if (normalized != pair.Value)
                            {
                                needsSave = true;
                            }
                        }

                        if (loadedSettings.Count !=
                            _settings.Count)
                        {
                            needsSave = true;
                        }
                    }

                    _canSave = true;
                    _initialized = true;

                    if (needsSave)
                    {
                        _savePending = true;

                        SaveInternal();
                    }

                    CheatLogger.Info(
                        "Настройки загружены.");
                }
                catch (Exception ex)
                {
                    _initialized = true;
                    _canSave = false;

                    CheatLogger.Error(
                        "Не удалось загрузить настройки.",
                        ex);
                }
            }
        }

        // ==========================================
        // ЧТЕНИЕ ГАЛОЧКИ
        // ==========================================

        public static bool Get(string key)
        {
            Initialize();

            lock (SyncRoot)
            {
                return _settings.TryGetValue(
                           key,
                           out string value) &&
                       bool.TryParse(
                           value,
                           out bool result) &&
                       result;
            }
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ГАЛОЧКИ
        // ==========================================

        public static void Set(string key, bool value)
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

            lock (SyncRoot)
            {
                if (_settings.TryGetValue(
                        key,
                        out string value) &&
                    int.TryParse(
                        value,
                        NumberStyles.Integer,
                        CultureInfo.InvariantCulture,
                        out int result))
                {
                    return result;
                }
            }

            return defaultValue;
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ЧИСЛОВОГО ЗНАЧЕНИЯ
        // ==========================================

        public static void SetInt(string key, int value)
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

                value = definition.Normalize(value);

                if (_settings.TryGetValue(
                        key,
                        out string oldValue) &&
                    oldValue == value)
                {
                    return;
                }

                _settings[key] = value;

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
            lock (SyncRoot)
            {
                if (!_initialized ||
                    !_canSave ||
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

        internal static Dictionary<string, string> GetSnapshot()
        {
            Initialize();

            lock (SyncRoot)
            {
                return new Dictionary<string, string>(
                    _settings,
                    StringComparer.Ordinal);
            }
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

            var nextSettings =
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
                        definition.Normalize(pair.Value);
                }
            }

            // ======================================
            // ОБРАБОТКА ЗАМОРОЗКИ ВОЗРАСТА
            // ======================================

            PlayerAgeBehavior ageBehavior =
                PlayerAgeBehavior.GetCurrent();

            bool oldNoAging =
                Get(PlayerAgeBehavior.NoAgingKey);

            bool newNoAging =
                nextSettings[PlayerAgeBehavior.NoAgingKey] ==
                "true";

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
                _settings = nextSettings;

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
                // Возвращаем результат сохранения.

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
                SettingsStorage.Save(_settings);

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