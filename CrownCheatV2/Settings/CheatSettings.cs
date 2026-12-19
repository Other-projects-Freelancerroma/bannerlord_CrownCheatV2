using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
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

                _settings = CreateDefaults();

                try
                {
                    bool exists = SettingsStorage.Exists();

                    if (exists)
                    {
                        var loadedSettings =
                            SettingsStorage.Load();

                        foreach (var pair in loadedSettings)
                        {
                            _settings[pair.Key] = pair.Value;
                        }
                    }

                    _canSave = true;
                    _initialized = true;

                    if (!exists)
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
        // НАСТРОЙКИ ПО УМОЛЧАНИЮ
        // ==========================================

        private static Dictionary<string, string> CreateDefaults()
        {
            return new Dictionary<string, string>(
                StringComparer.Ordinal)
            {
                // ПЕРСОНАЖ

                { "Player_NoAging", "false" },
                { "Player_TargetAge", "20" },
                { "Player_NoFatalIllness", "false" },

                // КУЗНЕЧНОЕ ДЕЛО

                { "Smithing_InfiniteStamina", "false" },
                { "Smithing_NoMaterialCost", "false" },

                // БИТВА: ПЕРСОНАЖ

                { "Player_Invulnerable", "false" },
                { "Player_MountInvulnerable", "false" },
                { "Player_OneHitKill", "false" },
                { "Player_CrushThrough", "false" },
                { "Player_Cleave", "false" },
                { "Player_InfiniteAmmo", "false" },
                { "Player_LootKilledEnemies", "false" },
                { "Player_StealthMode", "false" },

                // БИТВА: ОТРЯД

                { "Party_Invulnerable", "false" },
                { "Party_OneHitKill", "false" },
                { "Party_NoDeath", "false" },
                { "Party_InfiniteAmmo", "false" },
                { "Party_InfiniteShipAmmo", "false" },

                // ОТРЯД

                { "Party_NoFoodConsumption", "false" },
                { "Party_EnemiesIgnore", "false" },
                { "Party_InstantSiegeEngines", "false" },
                { "Party_NoEscapeLosses", "false" },
                { "Party_AllRecruitSlots", "false" },
                { "Party_AlwaysWinAutoBattle", "false" },
                { "Party_GuaranteedHideoutClear", "false" },

                // КЛАН

                { "Clan_CaravansSafe", "false" },
                { "Clan_PartiesSafe", "false" },
                { "Clan_VillagesSafe", "false" },

                // ПОСЕЛЕНИЯ КЛАНА

                { "Clan_ConstructionSlider", "0" },
                { "Clan_ExtraTownFood", "0" },
                { "Clan_ExtraTownLoyalty", "0" },
                { "Clan_ExtraTownSecurity", "0" },
                { "Clan_ExtraTownProsperity", "0" },
                { "Clan_ExtraTownMilitia", "0" },
                { "Clan_SettlementTaxMultiplier", "0" },

                // КОРОЛЕВСТВО

                { "Kingdom_InfiniteInfluence", "false" },
                { "Kingdom_AbsoluteSupport", "false" },
                { "Kingdom_DailyInfluence", "0" },

                // ОКРУЖЕНИЕ

                { "Global_AlwaysPersuade", "false" },
                { "Global_NoRelationLoss", "false" },
                { "Global_NoCrime", "false" },

                // ТОРГОВЛЯ

                { "Global_TradeExperienceMultiplier", "1" },
                { "Global_NoTradePenalty", "false" },

                // ФЛОТ

                { "Naval_ShipInvulnerability", "false" },
                { "Naval_AllUpgradePieces", "false" },
            };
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
                if (_settings.TryGetValue(
                        key,
                        out string oldValue) &&
                    oldValue == value)
                {
                    return;
                }

                // Новое значение сразу доступно
                // всем игровым патчам.

                _settings[key] = value;

                _savePending = true;

                if (saveImmediately)
                {
                    // Галочки сохраняются сразу.

                    SaveInternal();

                    CheatLogger.Info(
                        "Настройка изменена: " +
                        key + " = " + value);
                }
                else
                {
                    // Ползунки сохраняются после
                    // окончания изменения значения.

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
                // При временной ошибке записи
                // сохраняем изменения в памяти
                // и повторяем попытку позднее.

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