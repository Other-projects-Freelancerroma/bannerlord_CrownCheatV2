using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.UI.ViewModels;

namespace CrownCheatV2.Settings
{
    internal static class CheatRegistry
    {
        // ==========================================
        // РЕЕСТР ПОСТОЯННЫХ ЧИТОВ
        // ==========================================

        public static IReadOnlyList<CheatDefinition> All { get; } =
            Array.AsReadOnly(
                new CheatDefinition[]
                {
                    // ==============================
                    // ПЕРСОНАЖ
                    // ==============================

                    Toggle("Player_NoAging",
                        "Без старения",
                        CheatTabId.Player,
                        () => PlayerAgeBehavior.GetCurrent() != null),

                    Toggle("Player_NoFatalIllness",
                        "Без смертельной болезни",
                        CheatTabId.Player,
                        () => PatchManager.IsPlayerIllnessAvailable),

                    Toggle("Smithing_InfiniteStamina",
                        "Бесконечная выносливость",
                        CheatTabId.Player,
                        () => PatchManager.IsSmithingStaminaAvailable),

                    Toggle("Smithing_NoMaterialCost",
                        "Ковка без расхода материалов",
                        CheatTabId.Player,
                        () => PatchManager.IsSmithingMaterialsAvailable),

                    // ==============================
                    // ОТРЯД
                    // ==============================

                    Toggle("Party_EnemiesIgnore",
                        "Враги игнорируют отряд",
                        CheatTabId.Party,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle("Party_NoFoodConsumption",
                        "Без расхода продовольствия",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyFoodConsumptionAvailable),

                    Toggle("Party_InstantSiegeEngines",
                        "Мгновенное строительство осадных орудий",
                        CheatTabId.Party,
                        () => PatchManager.IsPartySiegeConstructionAvailable),

                    Toggle("Party_NoEscapeLosses",
                        "Без потерь при отступлении и осадах",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyEscapeLossesAvailable),

                    Toggle("Party_AllRecruitSlots",
                        "Все ячейки найма доступны",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyRecruitmentAvailable),

                    Toggle("Party_AlwaysWinAutoBattle",
                        "Всегда побеждать в автобитве",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyAutoBattleAvailable),

                    Toggle("Party_GuaranteedHideoutClear",
                        "Гарантированная зачистка укрытий",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyHideoutAvailable),

                    // ==============================
                    // КЛАН
                    // ==============================

                    Toggle("Clan_PartiesSafe",
                        "Безопасные отряды клана",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle("Clan_CaravansSafe",
                        "Безопасные караваны",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle("Clan_VillagesSafe",
                        "Безопасные деревни",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanVillageProtectionAvailable),

                    Slider("Clan_ConstructionSlider",
                        "Скорость строительства",
                        CheatTabId.Clan,
                        0, 50, 0, 1,
                        () => PatchManager.IsSettlementConstructionAvailable),

                    Slider("Clan_ExtraTownFood",
                        "Продовольствие в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementFoodAvailable),

                    Slider("Clan_ExtraTownLoyalty",
                        "Верность в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementLoyaltyAvailable),

                    Slider("Clan_ExtraTownSecurity",
                        "Безопасность в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementSecurityAvailable),

                    Slider("Clan_ExtraTownProsperity",
                        "Благополучие в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementProsperityAvailable),

                    Slider("Clan_ExtraTownMilitia",
                        "Ополчение в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementMilitiaAvailable),

                    Slider("Clan_SettlementTaxMultiplier",
                        "Множитель налогов",
                        CheatTabId.Clan,
                        0, 50, 0, 1,
                        () => PatchManager.IsSettlementTaxAvailable),

                    // ==============================
                    // КОРОЛЕВСТВО
                    // ==============================

                    Toggle("Kingdom_InfiniteInfluence",
                        "Бесконечное влияние",
                        CheatTabId.Kingdom,
                        () =>
                            PatchManager.IsFreeVotingAvailable &&
                            PatchManager.IsFreeProposalAvailable &&
                            PatchManager.IsKingdomActionCostsAvailable &&
                            PatchManager.IsArmyInfluenceAvailable &&
                            PatchManager.IsKingdomAffordabilityAvailable),

                    Toggle("Kingdom_AbsoluteSupport",
                        "Абсолютная поддержка",
                        CheatTabId.Kingdom,
                        () => PatchManager.IsAbsoluteSupportAvailable),

                    Slider("Kingdom_DailyInfluence",
                        "Влияние в день",
                        CheatTabId.Kingdom,
                        0, 100, 0, 0,
                        () => PatchManager.IsDailyInfluenceAvailable),

                    // ==============================
                    // ОКРУЖЕНИЕ
                    // ==============================

                    Toggle("Global_NoRelationLoss",
                        "Без потери отношений",
                        CheatTabId.World,
                        () => PatchManager.IsNoRelationLossAvailable),

                    Toggle("Global_AlwaysPersuade",
                        "Всегда убеждать",
                        CheatTabId.World,
                        () => PatchManager.IsAlwaysPersuadeAvailable),

                    Toggle("Global_NoCrime",
                        "Без авторитета преступника",
                        CheatTabId.World,
                        () => PatchManager.IsNoCrimeAvailable),

                    Slider("Global_TradeExperienceMultiplier",
                        "Опыт от торговли",
                        CheatTabId.World,
                        1, 10, 1, 1,
                        () => PatchManager.IsTradeExperienceAvailable),

                    Toggle("Global_NoTradePenalty",
                        "Без торгового штрафа",
                        CheatTabId.World,
                        () => PatchManager.IsNoTradePenaltyAvailable),

                    // ==============================
                    // БИТВА
                    // ==============================

                    Toggle("Player_Invulnerable",
                        "Бессмертие главного героя",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle("Player_MountInvulnerable",
                        "Бессмертие скакуна главного героя",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle("Party_Invulnerable",
                        "Бессмертие отряда",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle("Party_NoDeath",
                        "Оглушение отряда",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleNoDeathAvailable),

                    Toggle("Player_OneHitKill",
                        "Убийство с одного удара — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleOneHitKillAvailable),

                    Toggle("Party_OneHitKill",
                        "Убийство с одного удара — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleOneHitKillAvailable),

                    Toggle("Player_CrushThrough",
                        "Пробитие блока — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleBlockPenetrationAvailable),

                    Toggle("Player_Cleave",
                        "Рассечение — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleCleaveAvailable),

                    Toggle("Player_InfiniteAmmo",
                        "Бесконечные боеприпасы — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInfiniteAmmoAvailable),

                    Toggle("Party_InfiniteAmmo",
                        "Бесконечные боеприпасы — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInfiniteAmmoAvailable),

                    Toggle("Party_InfiniteShipAmmo",
                        "Бесконечные снаряды орудий",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleSiegeAmmoAvailable),

                    Toggle("Player_LootKilledEnemies",
                        "Полный сбор личных трофеев",
                        CheatTabId.Battle,
                        () => BattleLootBehavior.IsAvailable),

                    Toggle("Player_StealthMode",
                        "Режим скрытности — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleStealthAvailable),

                    // ==============================
                    // ФЛОТ
                    // ==============================

                    Toggle("Naval_ShipInvulnerability",
                        "Неуязвимость личного флота",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalShipInvulnerabilityAvailable),

                    Toggle("Naval_AllUpgradePieces",
                        "Все детали в любом порту",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalAllUpgradePiecesAvailable)
                });

        // ==========================================
        // БЫСТРЫЙ ПОИСК ПО КЛЮЧУ
        // ==========================================

        private static readonly
            Dictionary<string, CheatDefinition> ByKey =
                All.ToDictionary(
                    definition => definition.Key,
                    StringComparer.Ordinal);

        public static bool TryGet(
            string key,
            out CheatDefinition definition)
        {
            definition = null;

            return key != null &&
                   ByKey.TryGetValue(
                       key,
                       out definition);
        }

        // ==========================================
        // СОЗДАНИЕ ВАНИЛЬНОЙ КОНФИГУРАЦИИ
        // ==========================================

        public static Dictionary<string, string> CreateDefaults()
        {
            var result =
                new Dictionary<string, string>(
                    StringComparer.Ordinal);

            foreach (CheatDefinition definition in All)
            {
                result.Add(
                    definition.Key,
                    definition.GetDefaultValue());
            }

            return result;
        }

        // ==========================================
        // СОЗДАНИЕ ОПИСАНИЯ ГАЛОЧКИ
        // ==========================================

        private static CheatDefinition Toggle(
            string key,
            string name,
            CheatTabId tab,
            Func<bool> availability)
        {
            return new CheatDefinition(
                key,
                name,
                tab,
                availability);
        }

        // ==========================================
        // СОЗДАНИЕ ОПИСАНИЯ ПОЛЗУНКА
        // ==========================================

        private static CheatDefinition Slider(
            string key,
            string name,
            CheatTabId tab,
            int minValue,
            int maxValue,
            int defaultValue,
            int inactiveMaxValue,
            Func<bool> availability)
        {
            return new CheatDefinition(
                key,
                name,
                tab,
                minValue,
                maxValue,
                defaultValue,
                inactiveMaxValue,
                availability);
        }
    }
}