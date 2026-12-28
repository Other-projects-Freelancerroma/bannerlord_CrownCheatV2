using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.Logic.Patches.Player;
using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;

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

        private static volatile SettingsSnapshot
            _snapshot;

        private static bool _canSave;

        // ==========================================
        // ИЗМЕНЕНИЯ ПРИ НЕДОСТУПНОМ ФАЙЛЕ
        // ==========================================

        private static readonly Dictionary<string, string>
            PendingOverrides =
                new Dictionary<string, string>(
                    StringComparer.Ordinal);

        // ==========================================
        // ОТЛОЖЕННОЕ СОХРАНЕНИЕ
        // ==========================================

        private const double SaveDelaySeconds = 0.5;

        private const double RetryDelaySeconds = 5.0;

        private static bool _savePending;

        private static long _nextSaveTimestamp;

        private static long _nextLoadTimestamp;

        // ==========================================
        // ИНИЦИАЛИЗАЦИЯ
        // ==========================================

        public static void Initialize()
        {
            if (_snapshot != null)
                return;

            lock (SyncRoot)
            {
                if (_snapshot != null)
                    return;

                if (TryLoadSettings(
                        out Dictionary<string, string> settings,
                        out bool needsSave))
                {
                    _snapshot =
                        new SettingsSnapshot(settings);

                    _canSave = true;

                    _savePending = needsSave;

                    if (_savePending)
                    {
                        SaveInternal();
                    }

                    CheatLogger.Info(
                        "Настройки загружены.");
                }
                else
                {
                    // Если исходный файл недоступен,
                    // временно используем ванильные
                    // настройки.

                    _snapshot =
                        new SettingsSnapshot(
                            CheatRegistry.CreateDefaults());

                    // Запрещаем запись, пока исходный
                    // файл не будет успешно прочитан.

                    _canSave = false;

                    _savePending = false;

                    ScheduleLoadRetry();

                    CheatLogger.Warning(
                        "Временно используются настройки " +
                        "по умолчанию. Исходный файл " +
                        "не будет перезаписан.");
                }
            }
        }

        // ==========================================
        // ЗАГРУЗКА И НОРМАЛИЗАЦИЯ НАСТРОЕК
        // ==========================================

        private static bool TryLoadSettings(
            out Dictionary<string, string> settings,
            out bool needsSave)
        {
            settings = null;

            needsSave = false;

            try
            {
                Dictionary<string, string> loadedSettings =
                    SettingsStorage.Load(
                        out bool exists);

                Dictionary<string, string> normalizedSettings =
                    CheatRegistry.CreateDefaults();

                needsSave = !exists;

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

                    string normalized =
                        definition.Normalize(
                            pair.Value);

                    normalizedSettings[pair.Key] =
                        normalized;

                    if (normalized != pair.Value)
                    {
                        needsSave = true;
                    }
                }

                if (CheatRegistry.TryMigrateLegacyDailyGold(
                        loadedSettings,
                        out string migratedDailyGold))
                {
                    normalizedSettings[CheatKeys.CatalogDailyGoldPerDay] =
                        migratedDailyGold;

                    needsSave = true;
                }

                if (loadedSettings.Count !=
                    normalizedSettings.Count)
                {
                    needsSave = true;
                }

                settings = normalizedSettings;

                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error(
                    "Не удалось загрузить настройки.",
                    ex);

                return false;
            }
        }

        // ==========================================
        // ВОССТАНОВЛЕНИЕ ПОСЛЕ ОШИБКИ ЧТЕНИЯ
        // ==========================================

        private static void TryRecoverLoad(
            bool ignoreDelay = false)
        {
            if (_canSave)
                return;

            // Не восстанавливаем старые настройки
            // непосредственно во время кампании.
            //
            // Это исключает внезапное включение
            // ранее сохранённых читов в битве.

            if (Campaign.Current != null)
                return;

            if (!ignoreDelay &&
                Stopwatch.GetTimestamp() <
                _nextLoadTimestamp)
            {
                return;
            }

            if (!TryLoadSettings(
                    out Dictionary<string, string> settings,
                    out bool needsSave))
            {
                ScheduleLoadRetry();

                return;
            }

            // Объединяем восстановленные настройки
            // с изменениями, сделанными пользователем
            // в период недоступности файла.

            foreach (var pair in PendingOverrides)
            {
                if (!settings.TryGetValue(
                        pair.Key,
                        out string oldValue) ||
                    oldValue != pair.Value)
                {
                    settings[pair.Key] =
                        pair.Value;

                    needsSave = true;
                }
            }

            // Публикуем новый готовый снимок.

            _snapshot =
                new SettingsSnapshot(settings);

            PendingOverrides.Clear();

            _canSave = true;

            _savePending = needsSave;

            _nextLoadTimestamp = 0;

            _nextSaveTimestamp = 0;

            CheatLogger.Info(
                "Доступ к файлу настроек восстановлен. " +
                "Ожидающие изменения учтены.");
        }

        // ==========================================
        // ЧТЕНИЕ ГАЛОЧКИ
        // ==========================================

        public static bool Get(
            string key)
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

            bool moraleChanged = false;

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

                bool valueChanged =
                    !currentSnapshot.Values.TryGetValue(
                        key,
                        out string oldValue) ||
                    oldValue != value;

                // При доступном файле одинаковые
                // значения не требуют обработки.

                if (!valueChanged &&
                    _canSave)
                {
                    return;
                }

                if (valueChanged)
                {
                    Dictionary<string, string> nextSettings =
                        new Dictionary<string, string>(
                            currentSnapshot.Values,
                            StringComparer.Ordinal);

                    nextSettings[key] = value;

                    moraleChanged =
                        key == CheatKeys.PartyNoMoraleLoss;

                    _snapshot =
                        new SettingsSnapshot(
                            nextSettings);
                }

                // Если первоначальное чтение
                // не удалось, запоминаем только
                // явно изменённую настройку.

                if (!_canSave)
                {
                    PendingOverrides[key] = value;
                }

                _savePending = true;

                if (saveImmediately)
                {
                    if (_canSave)
                    {
                        SaveInternal();
                    }

                    CheatLogger.Info(
                        "Настройка изменена: " +
                        key + " = " + value);
                }
                else if (_canSave)
                {
                    ScheduleSave(
                        SaveDelaySeconds);
                }
            }

            if (moraleChanged)
            {
                PartyMoraleProtectionBehavior.GetCurrent()?.OnSettingChanged();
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
        // ПЛАНИРОВАНИЕ ПОВТОРНОГО ЧТЕНИЯ
        // ==========================================

        private static void ScheduleLoadRetry()
        {
            _nextLoadTimestamp =
                Stopwatch.GetTimestamp() +
                (long)(RetryDelaySeconds *
                       Stopwatch.Frequency);
        }

        // ==========================================
        // ПРОВЕРКА ОТЛОЖЕННЫХ ОПЕРАЦИЙ
        // ==========================================

        public static void UpdatePendingSave()
        {
            if (_snapshot == null)
                return;

            lock (SyncRoot)
            {
                // Если исходный файл не удалось
                // прочитать, сначала пытаемся
                // восстановить доступ к нему.

                if (!_canSave)
                {
                    TryRecoverLoad();

                    if (!_canSave)
                        return;
                }

                if (!_savePending)
                    return;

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

            if (CheatRegistry.TryMigrateLegacyDailyGold(
                    configuration,
                    out string migratedDailyGold))
            {
                nextSettings[CheatKeys.CatalogDailyGoldPerDay] =
                    migratedDailyGold;
            }

            SettingsSnapshot nextSnapshot =
                new SettingsSnapshot(nextSettings);

            bool oldNoMoraleLoss =
                Get(CheatKeys.PartyNoMoraleLoss);

            bool newNoMoraleLoss =
                nextSnapshot.BooleanValues.TryGetValue(
                    CheatKeys.PartyNoMoraleLoss,
                    out bool moraleEnabled) && moraleEnabled;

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
                _snapshot = nextSnapshot;

                // Применение конфигурации или сброс
                // заменяют все настройки целиком.
                //
                // Поэтому при недоступном файле
                // запоминаем все значения.

                if (!_canSave)
                {
                    PendingOverrides.Clear();

                    foreach (var pair in nextSettings)
                    {
                        PendingOverrides.Add(
                            pair.Key,
                            pair.Value);
                    }
                }

                _savePending = true;
            }

            try
            {
                // Актуализируем заморозку возраста.

                if (oldNoAging != newNoAging &&
                    ageBehavior != null)
                {
                    ageBehavior.RefreshAge();
                }

                if (oldNoMoraleLoss != newNoMoraleLoss)
                {
                    PartyMoraleProtectionBehavior.GetCurrent()?.OnSettingChanged();
                }

                // Учитываем уже начавшуюся
                // смертельную болезнь.

                if (PatchManager.IsPlayerIllnessAvailable &&
                    Get(PlayerIllnessPatch.SettingKey))
                {
                    PlayerIllnessPatch.ClearExistingIllness();
                }
            }
            finally
            {
                SaveSettings();
            }

            lock (SyncRoot)
            {
                return _canSave &&
                       !_savePending;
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
                // При явном запросе сохранения
                // разрешаем повторное чтение
                // без ожидания таймера.
                //
                // Ограничение активной кампании
                // при этом сохраняется.

                if (!_canSave)
                {
                    TryRecoverLoad(
                        ignoreDelay: true);

                    if (!_canSave)
                        return;
                }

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
            if (!_canSave ||
                !_savePending)
            {
                return;
            }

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
                // При ошибке записи не запрещаем
                // дальнейшее сохранение.
                //
                // Все изменения остаются в памяти.

                _savePending = true;

                ScheduleSave(
                    RetryDelaySeconds);

                CheatLogger.Error(
                    "Не удалось сохранить настройки. " +
                    "Будет выполнена повторная попытка.",
                    ex);
            }
        }
    }
}