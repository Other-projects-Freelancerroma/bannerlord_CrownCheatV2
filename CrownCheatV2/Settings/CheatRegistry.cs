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
        public static IReadOnlyList<CheatDefinition> All { get; } =
            Array.AsReadOnly(
                new CheatDefinition[]
                {
                    // Catalog

                    Slider(CheatKeys.CatalogDailyGoldPerDay,
                        "Динаров в день",
                        CheatTabId.Catalog,
                        0, 10000, 0, 0,
                        () => PatchManager.IsDailyGoldAvailable),

                    // Player

                    Toggle(CheatKeys.PlayerNoAging,
                        "Без старения",
                        CheatTabId.Player,
                        () => PlayerAgeBehavior.GetCurrent() != null),

                    Toggle(CheatKeys.PlayerNoFatalIllness,
                        "Без смертельной болезни",
                        CheatTabId.Player,
                        () => PatchManager.IsPlayerIllnessAvailable),

                    Toggle(CheatKeys.SmithingInfiniteStamina,
                        "Бесконечная выносливость",
                        CheatTabId.Smithing,
                        () => PatchManager.IsSmithingStaminaAvailable),

                    Toggle(CheatKeys.SmithingNoMaterialCost,
                        "Ковка без расхода материалов",
                        CheatTabId.Smithing,
                        () => PatchManager.IsSmithingMaterialsAvailable),

                    Toggle(CheatKeys.SmithingAllPartsAvailable,
                        "Открыть все детали оружия",
                        CheatTabId.Smithing,
                        () => PatchManager.IsSmithingPartsAvailable),

                    Slider(CheatKeys.SmithingSwingSpeed,
                        "Скорость взмаха (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingThrustSpeed,
                        "Скорость укола (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingSwingDamage,
                        "Урон от взмаха (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingThrustDamage,
                        "Урон от укола (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingHandling,
                        "Управляемость (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingMissileSpeed,
                        "Скорость полёта (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    Slider(CheatKeys.SmithingMissileDamage,
                        "Урон при броске (%)",
                        CheatTabId.Smithing,
                        0, 100, 0, 0,
                        () => PatchManager.IsSmithingWeaponStatsAvailable),

                    // Party

                    Toggle(CheatKeys.PartyEnemiesIgnore,
                        "Враги игнорируют отряд",
                        CheatTabId.Party,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle(CheatKeys.PartyNoFoodConsumption,
                        "Без расхода продовольствия",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyFoodConsumptionAvailable),

                    Toggle(CheatKeys.PartyNoMoraleLoss,
                        "Без снижения морали",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyMoraleProtectionAvailable),

                    Toggle(CheatKeys.PartyInstantSiegeEngines,
                        "Мгновенное строительство осадных орудий",
                        CheatTabId.Party,
                        () => PatchManager.IsPartySiegeConstructionAvailable),

                    Toggle(CheatKeys.PartyNoEscapeLosses,
                        "Без потерь при отступлении и осадах",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyEscapeLossesAvailable),

                    Toggle(CheatKeys.PartyAllRecruitSlots,
                        "Все ячейки найма доступны",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyRecruitmentAvailable),

                    Toggle(CheatKeys.PartyNoPrisonerEscape,
                        "Пленники не сбегают",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyPrisonerEscapeAvailable),

                    Toggle(CheatKeys.PartyAlwaysWinAutoBattle,
                        "Всегда побеждать в автобитве",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyAutoBattleAvailable),

                    Toggle(CheatKeys.PartyGuaranteedHideoutClear,
                        "Гарантированная зачистка укрытий",
                        CheatTabId.Party,
                        () => PatchManager.IsPartyHideoutAvailable),

                    // Clan

                    Toggle(CheatKeys.ClanPartiesSafe,
                        "Безопасные отряды клана",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle(CheatKeys.ClanCaravansSafe,
                        "Безопасные караваны",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanPartyProtectionAvailable),

                    Toggle(CheatKeys.ClanVillagesSafe,
                        "Безопасные деревни",
                        CheatTabId.Clan,
                        () => PatchManager.IsClanVillageProtectionAvailable),

                    Toggle(CheatKeys.ClanAlwaysWinAutoBattle,
                        "Всегда побеждать отрядам клана",
                        CheatTabId.Clan,
                        () => PatchManager.IsPartyAutoBattleAvailable),

                    Toggle(CheatKeys.ClanCaravansAlwaysWinAutoBattle,
                        "Всегда побеждать караванам клана",
                        CheatTabId.Clan,
                        () => PatchManager.IsPartyAutoBattleAvailable),

                    Slider(CheatKeys.ClanConstructionSlider,
                        "Скорость строительства",
                        CheatTabId.Clan,
                        0, 50, 0, 1,
                        () => PatchManager.IsSettlementConstructionAvailable),

                    Slider(CheatKeys.ClanExtraTownFood,
                        "Продовольствие в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementFoodAvailable),

                    Slider(CheatKeys.ClanExtraTownLoyalty,
                        "Верность в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementLoyaltyAvailable),

                    Slider(CheatKeys.ClanExtraTownSecurity,
                        "Безопасность в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementSecurityAvailable),

                    Slider(CheatKeys.ClanExtraTownProsperity,
                        "Благополучие в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementProsperityAvailable),

                    Slider(CheatKeys.ClanExtraTownMilitia,
                        "Ополчение в день",
                        CheatTabId.Clan,
                        0, 50, 0, 0,
                        () => PatchManager.IsSettlementMilitiaAvailable),

                    Slider(CheatKeys.ClanSettlementTaxMultiplier,
                        "Множитель налогов",
                        CheatTabId.Clan,
                        0, 50, 0, 1,
                        () => PatchManager.IsSettlementTaxAvailable),

                    // Kingdom

                    Toggle(CheatKeys.KingdomInfiniteInfluence,
                        "Бесконечное влияние",
                        CheatTabId.Kingdom,
                        () => PatchManager.IsInfiniteInfluenceAvailable),

                    Toggle(CheatKeys.KingdomAbsoluteSupport,
                        "Абсолютная поддержка",
                        CheatTabId.Kingdom,
                        () => PatchManager.IsAbsoluteSupportAvailable),

                    Slider(CheatKeys.KingdomDailyInfluence,
                        "Влияние в день",
                        CheatTabId.Kingdom,
                        0, 100, 0, 0,
                        () => PatchManager.IsDailyInfluenceAvailable),

                    // World

                    Toggle(CheatKeys.GlobalMapTeleport,
                        "Телепортация (Ctrl + ЛКМ)",
                        CheatTabId.World,
                        () => PatchManager.IsMapTeleportAvailable),

                    Toggle(CheatKeys.GlobalNoRelationLoss,
                        "Без потери отношений",
                        CheatTabId.World,
                        () => PatchManager.IsNoRelationLossAvailable),

                    Toggle(CheatKeys.GlobalAlwaysPersuade,
                        "Всегда убеждать",
                        CheatTabId.World,
                        () => PatchManager.IsAlwaysPersuadeAvailable),

                    Toggle(CheatKeys.GlobalAlwaysAcceptBarter,
                        "Любой бартер принимается",
                        CheatTabId.World,
                        () => PatchManager.IsAlwaysAcceptBarterAvailable),

                    Toggle(CheatKeys.GlobalNoCrime,
                        "Без авторитета преступника",
                        CheatTabId.World,
                        () => PatchManager.IsNoCrimeAvailable),

                    Toggle(CheatKeys.GlobalNoTradePenalty,
                        "Без торгового штрафа",
                        CheatTabId.World,
                        () => PatchManager.IsNoTradePenaltyAvailable),

                    Toggle(CheatKeys.GlobalRevealWanderers,
                        "Раскрыть информацию о странниках",
                        CheatTabId.World,
                        () => PatchManager.IsWandererInformationAvailable),

                    // Battle

                    Toggle(CheatKeys.PlayerInvulnerable,
                        "Бессмертие главного героя",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle(CheatKeys.PlayerMountInvulnerable,
                        "Бессмертие скакуна главного героя",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle(CheatKeys.PartyInvulnerable,
                        "Бессмертие отряда",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInvulnerabilityAvailable),

                    Toggle(CheatKeys.PartyNoDeath,
                        "Оглушение отряда",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleNoDeathAvailable),

                    Toggle(CheatKeys.PlayerOneHitKill,
                        "Убийство с одного удара — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleOneHitKillAvailable),

                    Toggle(CheatKeys.PartyOneHitKill,
                        "Убийство с одного удара — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleOneHitKillAvailable),

                    Toggle(CheatKeys.PlayerMassDefeat,
                        "Мгновенное поражение врагов",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleMassDefeatAvailable),

                    Toggle(CheatKeys.PlayerCrushThrough,
                        "Пробитие блока — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleBlockPenetrationAvailable),

                    Toggle(CheatKeys.PartyCrushThrough,
                        "Пробитие блока — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleBlockPenetrationAvailable),

                    Toggle(CheatKeys.PlayerCleave,
                        "Рассечение — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleCleaveAvailable),

                    Toggle(CheatKeys.PartyCleave,
                        "Рассечение — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleCleaveAvailable),

                    Slider(CheatKeys.PlayerRangedReloadSpeed,
                        "Скорость перезарядки арбалета — ГГ",
                        CheatTabId.Battle,
                        0, 10, 0, 1,
                        () => PatchManager.IsBattleRangedReloadAvailable),

                    Toggle(CheatKeys.PlayerInfiniteAmmo,
                        "Бесконечные боеприпасы — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInfiniteAmmoAvailable),

                    Toggle(CheatKeys.PartyInfiniteAmmo,
                        "Бесконечные боеприпасы — отряд",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleInfiniteAmmoAvailable),

                    Toggle(CheatKeys.PartyInfiniteShipAmmo,
                        "Бесконечные снаряды орудий",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleSiegeAmmoAvailable),

                    Toggle(CheatKeys.PlayerLootKilledEnemies,
                        "Полный сбор личных трофеев",
                        CheatTabId.Battle,
                        () => BattleLootBehavior.IsAvailable),

                    Toggle(CheatKeys.PlayerStealthMode,
                        "Режим скрытности — ГГ",
                        CheatTabId.Battle,
                        () => PatchManager.IsBattleStealthAvailable),

                    // Naval

                    Toggle(CheatKeys.NavalCampaignShipInvulnerability,
                        "Неуязвимость флота в путешествии",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalCampaignShipInvulnerabilityAvailable),

                    Toggle(CheatKeys.NavalShipInvulnerability,
                        "Неуязвимость личного флота",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalShipInvulnerabilityAvailable),

                    Toggle(CheatKeys.NavalShipRamOneHit,
                        "Смертельный таран — ГГ",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalShipRamOneHitAvailable),

                    Toggle(CheatKeys.NavalShipWeaponOneHit,
                        "Смертельный выстрел из орудия — ГГ",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalShipWeaponOneHitAvailable),

                    Slider(CheatKeys.NavalShipWeaponReloadSpeed,
                        "Скорость перезарядки орудий — ГГ",
                        CheatTabId.Naval,
                        0, 10, 0, 1,
                        () => PatchManager.IsNavalShipWeaponReloadAvailable),

                    Slider(CheatKeys.NavalShipSpeed,
                        "Ходовые характеристики корабля",
                        CheatTabId.Naval,
                        0, 10, 0, 1,
                        () => PatchManager.IsNavalShipPropulsionAvailable),

                    Slider(CheatKeys.NavalShipManeuverability,
                        "Маневренность корабля",
                        CheatTabId.Naval,
                        0, 10, 0, 1,
                        () => PatchManager.IsNavalShipManeuverabilityAvailable),

                    Slider(CheatKeys.NavalShipSailHandling,
                        "Управление парусами",
                        CheatTabId.Naval,
                        0, 10, 0, 1,
                        () => PatchManager.IsNavalShipSailHandlingAvailable),

                    Toggle(CheatKeys.NavalAllUpgradePieces,
                        "Все детали в любом порту",
                        CheatTabId.Naval,
                        () => PatchManager.IsNavalAllUpgradePiecesAvailable)
                }
                .Concat(
                    SkillLearningSettings.CreateDefinitions())
                .ToArray());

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

        // Старые версии: галочка + сумма. Новая версия: только сумма.
        // Невключённый доход нельзя случайно активировать при обновлении.
        internal static bool TryMigrateLegacyDailyGold(
            IDictionary<string, string> source,
            out string migratedAmount)
        {
            migratedAmount = null;

            if (source == null ||
                source.ContainsKey(CheatKeys.CatalogDailyGoldPerDay))
            {
                return false;
            }

            bool hasEnabled = source.TryGetValue(
                CheatKeys.CatalogDailyGoldEnabled,
                out string oldEnabled);

            bool hasAmount = source.TryGetValue(
                CheatKeys.CatalogDailyGoldAmount,
                out string oldAmount);

            if (!hasEnabled && !hasAmount)
                return false;

            migratedAmount = "0";

            if (hasEnabled &&
                bool.TryParse(oldEnabled, out bool enabled) &&
                enabled &&
                TryGet(CheatKeys.CatalogDailyGoldPerDay,
                    out CheatDefinition definition))
            {
                // Сохраняем заданную сумму включённого дохода.
                // Если сумма отсутствовала, используем прежний default.
                migratedAmount = definition.Normalize(
                    hasAmount ? oldAmount : "1000");
            }

            return true;
        }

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

        private static CheatDefinition Slider(
            string key,
            string name,
            CheatTabId tab,
            int minValue,
            int maxValue,
            int defaultValue,
            int inactiveMaxValue,
            Func<bool> availability,
            bool isParameterOnly = false)
        {
            return new CheatDefinition(
                key,
                name,
                tab,
                minValue,
                maxValue,
                defaultValue,
                inactiveMaxValue,
                availability,
                isParameterOnly);
        }
    }
}