using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

using HarmonyLib;

using CrownCheatV2.Logic.Patches.Player;
using CrownCheatV2.Logic.Patches.Smithing;
using CrownCheatV2.Logic.Patches.Kingdom;
using CrownCheatV2.Logic.Patches.Settlements;
using CrownCheatV2.Logic.Patches.ClanProtection;
using CrownCheatV2.Logic.Patches.Party;
using CrownCheatV2.Logic.Patches.Battle;
using CrownCheatV2.UI.Patches;

namespace CrownCheatV2.Core
{
    internal static partial class PatchManager
    {
        private const string HarmonyId =
            "CrownCheatV2.Core";

        private const string DropdownInitializationHarmonyId =
            "CrownCheatV2.UI.DropdownInitialization";

        private const string CatalogDiscardWarningHarmonyId =
            "CrownCheatV2.UI.CatalogDiscardWarning";

        private const string PlayerIllnessHarmonyId =
            "CrownCheatV2.Player.Illness";

        private const string SkillExperienceMultiplierHarmonyId =
            "CrownCheatV2.Player.SkillExperienceMultiplier";

        private const string SmithingStaminaHarmonyId =
            "CrownCheatV2.Smithing.Stamina";

        private const string SmithingMaterialsHarmonyId =
            "CrownCheatV2.Smithing.Materials";

        private const string SmithingPartsHarmonyId =
            "CrownCheatV2.Smithing.Parts";

        private const string SmithingWeaponStatsHarmonyId =
            "CrownCheatV2.Smithing.WeaponStats";

        private const string FreeVotingHarmonyId =
            "CrownCheatV2.Kingdom.FreeVoting";

        private const string FreeProposalHarmonyId =
            "CrownCheatV2.Kingdom.FreeProposals";

        private const string AbsoluteSupportHarmonyId =
            "CrownCheatV2.Kingdom.AbsoluteSupport";

        private const string KingdomActionCostsHarmonyId =
            "CrownCheatV2.Kingdom.ActionCosts";

        private const string ArmyInfluenceHarmonyId =
            "CrownCheatV2.Kingdom.ArmyInfluence";

        private const string KingdomAffordabilityHarmonyId =
            "CrownCheatV2.Kingdom.Affordability";

        private const string DailyGoldHarmonyId =
            "CrownCheatV2.Player.DailyGold";

        private const string DailyInfluenceHarmonyId =
            "CrownCheatV2.Kingdom.DailyInfluence";

        private const string SettlementFoodHarmonyId =
            "CrownCheatV2.Settlements.Food";

        private const string SettlementLoyaltyHarmonyId =
            "CrownCheatV2.Settlements.Loyalty";

        private const string SettlementSecurityHarmonyId =
            "CrownCheatV2.Settlements.Security";

        private const string SettlementProsperityHarmonyId =
            "CrownCheatV2.Settlements.Prosperity";

        private const string SettlementMilitiaHarmonyId =
            "CrownCheatV2.Settlements.Militia";

        private const string SettlementConstructionHarmonyId =
            "CrownCheatV2.Settlements.Construction";

        private const string SettlementTaxHarmonyId =
            "CrownCheatV2.Settlements.Tax";

        private const string ClanPartyProtectionHarmonyId =
            "CrownCheatV2.Clan.PartyProtection";

        private const string ClanVillageProtectionHarmonyId =
            "CrownCheatV2.Clan.VillageProtection";

        private const string PartyMoraleProtectionHarmonyId =
            "CrownCheatV2.Party.MoraleProtection";

        private const string PartyFoodConsumptionHarmonyId =
            "CrownCheatV2.Party.FoodConsumption";

        private const string PartySiegeConstructionHarmonyId =
            "CrownCheatV2.Party.SiegeConstruction";

        private const string PartyEscapeLossesHarmonyId =
            "CrownCheatV2.Party.EscapeLosses";

        private const string PartyRecruitmentHarmonyId =
            "CrownCheatV2.Party.Recruitment";

        private const string PartyPrisonerEscapeHarmonyId =
            "CrownCheatV2.Party.PrisonerEscape";

        private const string PersonalPrisonerStorageHarmonyId =
            "CrownCheatV2.Party.PersonalPrisonerStorage";

        private const string PartyAutoBattleHarmonyId =
            "CrownCheatV2.Party.AutoBattle";

        private const string PartyHideoutHarmonyId =
            "CrownCheatV2.Party.Hideout";

        private const string BattleInvulnerabilityHarmonyId =
            "CrownCheatV2.Battle.Invulnerability";

        private const string BattleNoDeathHarmonyId =
            "CrownCheatV2.Battle.NoDeath";

        private const string BattleOneHitKillHarmonyId =
            "CrownCheatV2.Battle.OneHitKill";

        private const string BattleMassDefeatHarmonyId =
            "CrownCheatV2.Battle.MassDefeat";

        private const string BattleBlockPenetrationHarmonyId =
            "CrownCheatV2.Battle.BlockPenetration";

        private const string BattleCleaveHarmonyId =
            "CrownCheatV2.Battle.Cleave";

        private const string BattleRangedReloadHarmonyId =
            "CrownCheatV2.Battle.RangedReload";

        private const string BattleInfiniteAmmoHarmonyId =
            "CrownCheatV2.Battle.InfiniteAmmo";

        private const string BattleSiegeAmmoHarmonyId =
            "CrownCheatV2.Battle.SiegeAmmo";

        private const string BattleStealthHarmonyId =
            "CrownCheatV2.Battle.Stealth";

        private static Harmony _harmony;

        private static bool _initializationAttempted;

        private static bool _isDropdownInitializationAvailable;

        internal static bool IsCatalogDiscardWarningAvailable
        { get; private set; }

        private static readonly List<string> RegisteredHarmonyIds =
            new List<string>();

        public static bool IsInitialized { get; private set; }

        public static bool BattleInitializationAttempted
        {
            get;
            private set;
        }

        public static string StatusMessage { get; private set; } =
            "Harmony не инициализирован";

        // Player

        public static bool IsPlayerIllnessAvailable { get; private set; }

        public static bool IsSkillExperienceMultiplierAvailable { get; private set; }

        public static bool IsSmithingStaminaAvailable { get; private set; }

        public static bool IsSmithingMaterialsAvailable { get; private set; }

        public static bool IsSmithingPartsAvailable { get; private set; }

        public static bool IsSmithingWeaponStatsAvailable { get; private set; }

        // Kingdom

        public static bool IsFreeVotingAvailable { get; private set; }

        public static bool IsFreeProposalAvailable { get; private set; }

        public static bool IsAbsoluteSupportAvailable { get; private set; }

        public static bool IsKingdomActionCostsAvailable { get; private set; }

        public static bool IsArmyInfluenceAvailable { get; private set; }

        public static bool IsKingdomAffordabilityAvailable { get; private set; }

        public static bool IsInfiniteInfluenceAvailable =>
            IsInitialized &&
            IsFreeVotingAvailable &&
            IsFreeProposalAvailable &&
            IsKingdomActionCostsAvailable &&
            IsArmyInfluenceAvailable &&
            IsKingdomAffordabilityAvailable;

        public static bool IsDailyInfluenceAvailable { get; private set; }

        public static bool IsDailyGoldAvailable { get; private set; }

        // Settlements

        public static bool IsSettlementFoodAvailable { get; private set; }

        public static bool IsSettlementLoyaltyAvailable { get; private set; }

        public static bool IsSettlementSecurityAvailable { get; private set; }

        public static bool IsSettlementProsperityAvailable { get; private set; }

        public static bool IsSettlementMilitiaAvailable { get; private set; }

        public static bool IsSettlementConstructionAvailable { get; private set; }

        public static bool IsSettlementTaxAvailable { get; private set; }

        // Clan

        public static bool IsClanPartyProtectionAvailable { get; private set; }

        public static bool IsClanVillageProtectionAvailable { get; private set; }

        // Party

        public static bool IsPartyMoraleProtectionAvailable { get; private set; }

        public static bool IsPartyFoodConsumptionAvailable { get; private set; }

        public static bool IsPartySiegeConstructionAvailable { get; private set; }

        public static bool IsPartyEscapeLossesAvailable { get; private set; }

        public static bool IsPartyRecruitmentAvailable { get; private set; }

        public static bool IsPartyPrisonerEscapeAvailable { get; private set; }

        internal static bool IsPersonalPrisonerStorageAvailable { get; private set; }

        public static bool IsPartyAutoBattleAvailable { get; private set; }

        public static bool IsPartyHideoutAvailable { get; private set; }

        // Battle

        public static bool IsBattleInvulnerabilityAvailable { get; private set; }

        public static bool IsBattleNoDeathAvailable { get; private set; }

        public static bool IsBattleOneHitKillAvailable { get; private set; }

        public static bool IsBattleMassDefeatAvailable { get; private set; }

        public static bool IsBattleBlockPenetrationAvailable { get; private set; }

        public static bool IsBattleCleaveAvailable { get; private set; }

        public static bool IsBattleRangedReloadAvailable { get; private set; }

        public static bool IsBattleInfiniteAmmoAvailable { get; private set; }

        public static bool IsBattleSiegeAmmoAvailable { get; private set; }

        public static bool IsBattleStealthAvailable { get; private set; }

        // Initialization

        public static bool Initialize()
        {
            if (IsInitialized)
                return true;

            if (_initializationAttempted)
                return false;

            _initializationAttempted = true;

            bool compatibilityPassed = false;

            try
            {
                RegisteredHarmonyIds.Add(HarmonyId);

                _harmony = new Harmony(HarmonyId);

                if (!RunCompatibilityTest())
                {
                    throw new InvalidOperationException(
                        "Harmony compatibility test failed.");
                }

                compatibilityPassed = true;

                CheatLogger.Info(
                    "Harmony compatibility test passed.");

                InstallPlayerPatches();
                InstallKingdomPatches();
                InstallSettlementPatches();
                InstallClanPatches();
                InstallPartyPatches();
                InstallWorldPatches();

                _isDropdownInitializationAvailable =
                    InstallGroup(
                        DropdownInitializationHarmonyId,
                        DropdownInitializationPatch.Install);

                IsCatalogDiscardWarningAvailable = InstallGroup(
                    CatalogDiscardWarningHarmonyId,
                    CatalogDiscardWarningPatch.Install);

                CheatLogger.Info(
                    "Battle, naval and wanderer information patches " +
                    "deferred until campaign map.");

                IsInitialized = true;

                UpdateStatusMessage();

                return true;
            }
            catch (Exception exception)
            {
                IsInitialized = false;

                CheatLogger.Error(
                    "Harmony initialization failed.",
                    exception);

                bool rollbackSucceeded =
                    RollbackFrom(0);

                ResetCampaignAvailability();
                ResetBattleAvailability();

                _harmony = null;

                if (!rollbackSucceeded)
                {
                    StatusMessage =
                        "Ошибка отката Harmony. " +
                        "Необходим перезапуск игры.";
                }
                else
                {
                    StatusMessage = compatibilityPassed
                        ? "Ошибка инициализации Harmony"
                        : "Ошибка проверки совместимости Harmony";
                }

                CheatLogger.Error(StatusMessage);

                return false;
            }
        }

        // Deferred initialization

        public static void InitializeBattlePatches()
        {
            if (!IsInitialized)
                return;

            if (BattleInitializationAttempted)
                return;

            BattleInitializationAttempted = true;

            int rollbackStartIndex =
                RegisteredHarmonyIds.Count;

            try
            {
                CheatLogger.Info(
                    "Deferred initialization started.");

                InstallBattlePatches();

                InstallNavalPatches();

                // Мораль использует модели War Sails.
                // Регистрируем защиту вместе с отложенными патчами.
                IsPartyMoraleProtectionAvailable = InstallGroup(
                    PartyMoraleProtectionHarmonyId,
                    PartyMoraleProtectionPatch.Install);

                // Энциклопедия использует игровые
                // интерфейсные классы и тексты.
                //
                // Регистрируем её патчи только
                // после выхода на глобальную карту.

                InstallWandererInformationPatch();

                UpdateStatusMessage();

                CheatLogger.Info(
                    "Deferred initialization completed.");
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Deferred initialization failed.",
                    exception);

                bool rollbackSucceeded =
                    RollbackFrom(rollbackStartIndex);

                ResetBattleAvailability();

                IsWandererInformationAvailable = false;

                StatusMessage = rollbackSucceeded
                    ? "Harmony загружен, отложенные читы недоступны"
                    : "Ошибка отката отложенных патчей. Необходим перезапуск игры.";

                CheatLogger.Error(StatusMessage);
            }
        }

        // Player patches

        private static void InstallPlayerPatches()
        {
            IsDailyGoldAvailable = InstallGroup(
                DailyGoldHarmonyId,
                DailyGoldPatch.Install);

            IsPlayerIllnessAvailable = InstallGroup(
                PlayerIllnessHarmonyId,
                PlayerIllnessPatch.Install);

            IsSkillExperienceMultiplierAvailable = InstallGroup(
                SkillExperienceMultiplierHarmonyId,
                SkillExperienceMultiplierPatch.Install);

            IsSmithingStaminaAvailable = InstallGroup(
                SmithingStaminaHarmonyId,
                SmithingStaminaPatch.Install);

            IsSmithingMaterialsAvailable = InstallGroup(
                SmithingMaterialsHarmonyId,
                SmithingMaterialsPatch.Install);

            IsSmithingPartsAvailable = InstallGroup(
                SmithingPartsHarmonyId,
                SmithingPartsPatch.Install);

            IsSmithingWeaponStatsAvailable = InstallGroup(
                SmithingWeaponStatsHarmonyId,
                SmithingWeaponStatsPatch.Install);
        }

        // Kingdom patches

        private static void InstallKingdomPatches()
        {
            IsFreeVotingAvailable = InstallGroup(
                FreeVotingHarmonyId,
                FreeVotingPatch.Install);

            IsFreeProposalAvailable = InstallGroup(
                FreeProposalHarmonyId,
                FreeProposalPatch.Install);

            IsAbsoluteSupportAvailable = InstallGroup(
                AbsoluteSupportHarmonyId,
                AbsoluteSupportPatch.Install);

            IsKingdomActionCostsAvailable = InstallGroup(
                KingdomActionCostsHarmonyId,
                KingdomActionCostsPatch.Install);

            IsArmyInfluenceAvailable = InstallGroup(
                ArmyInfluenceHarmonyId,
                ArmyInfluencePatch.Install);

            IsKingdomAffordabilityAvailable = InstallGroup(
                KingdomAffordabilityHarmonyId,
                KingdomAffordabilityPatch.Install);

            IsDailyInfluenceAvailable = InstallGroup(
                DailyInfluenceHarmonyId,
                DailyInfluencePatch.Install);
        }

        // Settlement patches

        private static void InstallSettlementPatches()
        {
            IsSettlementFoodAvailable = InstallGroup(
                SettlementFoodHarmonyId,
                SettlementGrowthPatch.InstallFood);

            IsSettlementLoyaltyAvailable = InstallGroup(
                SettlementLoyaltyHarmonyId,
                SettlementGrowthPatch.InstallLoyalty);

            IsSettlementSecurityAvailable = InstallGroup(
                SettlementSecurityHarmonyId,
                SettlementGrowthPatch.InstallSecurity);

            IsSettlementProsperityAvailable = InstallGroup(
                SettlementProsperityHarmonyId,
                SettlementGrowthPatch.InstallProsperity);

            IsSettlementMilitiaAvailable = InstallGroup(
                SettlementMilitiaHarmonyId,
                SettlementGrowthPatch.InstallMilitia);

            IsSettlementConstructionAvailable = InstallGroup(
                SettlementConstructionHarmonyId,
                SettlementEconomyPatch.InstallConstruction);

            IsSettlementTaxAvailable = InstallGroup(
                SettlementTaxHarmonyId,
                SettlementEconomyPatch.InstallTax);
        }

        // Clan patches

        private static void InstallClanPatches()
        {
            IsClanPartyProtectionAvailable = InstallGroup(
                ClanPartyProtectionHarmonyId,
                ClanPartyProtectionPatch.Install);

            IsClanVillageProtectionAvailable = InstallGroup(
                ClanVillageProtectionHarmonyId,
                ClanVillageProtectionPatch.Install);
        }

        // Party patches

        private static void InstallPartyPatches()
        {
            IsPartyFoodConsumptionAvailable = InstallGroup(
                PartyFoodConsumptionHarmonyId,
                PartyFoodConsumptionPatch.Install);

            IsPartySiegeConstructionAvailable = InstallGroup(
                PartySiegeConstructionHarmonyId,
                PartySiegeConstructionPatch.Install);

            IsPartyEscapeLossesAvailable = InstallGroup(
                PartyEscapeLossesHarmonyId,
                PartyEscapeLossesPatch.Install);

            IsPartyRecruitmentAvailable = InstallGroup(
                PartyRecruitmentHarmonyId,
                PartyRecruitmentPatch.Install);

            IsPartyPrisonerEscapeAvailable = InstallGroup(
                PartyPrisonerEscapeHarmonyId,
                PartyPrisonerEscapePatch.Install);

            IsPersonalPrisonerStorageAvailable = InstallGroup(
                PersonalPrisonerStorageHarmonyId,
                PersonalPrisonerStoragePatch.Install);

            IsPartyAutoBattleAvailable = InstallGroup(
                PartyAutoBattleHarmonyId,
                PartyAutoBattlePatch.Install);

            IsPartyHideoutAvailable = InstallGroup(
                PartyHideoutHarmonyId,
                PartyHideoutPatch.Install);
        }

        // Battle patches

        private static void InstallBattlePatches()
        {
            IsBattleInvulnerabilityAvailable = InstallGroup(
                BattleInvulnerabilityHarmonyId,
                BattleInvulnerabilityPatch.Install);

            IsBattleNoDeathAvailable = InstallGroup(
                BattleNoDeathHarmonyId,
                BattleNoDeathPatch.Install);

            IsBattleOneHitKillAvailable = InstallGroup(
                BattleOneHitKillHarmonyId,
                BattleOneHitKillPatch.Install);

            IsBattleMassDefeatAvailable = InstallGroup(
                BattleMassDefeatHarmonyId,
                BattleMassDefeatPatch.Install);

            IsBattleBlockPenetrationAvailable = InstallGroup(
                BattleBlockPenetrationHarmonyId,
                BattleBlockPenetrationPatch.Install);

            IsBattleCleaveAvailable = InstallGroup(
                BattleCleaveHarmonyId,
                BattleCleavePatch.Install);

            IsBattleRangedReloadAvailable = InstallGroup(
                BattleRangedReloadHarmonyId,
                BattleRangedReloadPatch.Install);

            IsBattleInfiniteAmmoAvailable = InstallGroup(
                BattleInfiniteAmmoHarmonyId,
                BattleInfiniteAmmoPatch.Install);

            IsBattleSiegeAmmoAvailable = InstallGroup(
                BattleSiegeAmmoHarmonyId,
                BattleSiegeAmmoPatch.Install);

            IsBattleStealthAvailable = InstallGroup(
                BattleStealthHarmonyId,
                BattleStealthPatch.Install);
        }

        // Availability

        private static bool AllCampaignPatchesAvailable()
        {
            return IsPlayerIllnessAvailable &&
                   IsSkillExperienceMultiplierAvailable &&
                   IsSmithingStaminaAvailable &&
                   IsSmithingMaterialsAvailable &&
                   IsSmithingPartsAvailable &&
                   IsSmithingWeaponStatsAvailable &&
                   IsInfiniteInfluenceAvailable &&
                   IsAbsoluteSupportAvailable &&
                   IsDailyInfluenceAvailable &&
                   IsDailyGoldAvailable &&
                   IsSettlementFoodAvailable &&
                   IsSettlementLoyaltyAvailable &&
                   IsSettlementSecurityAvailable &&
                   IsSettlementProsperityAvailable &&
                   IsSettlementMilitiaAvailable &&
                   IsSettlementConstructionAvailable &&
                   IsSettlementTaxAvailable &&
                   IsClanPartyProtectionAvailable &&
                   IsClanVillageProtectionAvailable &&
                   IsPartyFoodConsumptionAvailable &&
                   IsPartySiegeConstructionAvailable &&
                   IsPartyEscapeLossesAvailable &&
                   IsPartyRecruitmentAvailable &&
                   IsPartyPrisonerEscapeAvailable &&
                   IsPersonalPrisonerStorageAvailable &&
                   IsPartyAutoBattleAvailable &&
                   IsPartyHideoutAvailable &&
                   IsMapTeleportAvailable &&
                   IsNoRelationLossAvailable &&
                   IsAlwaysPersuadeAvailable &&
                   IsAlwaysAcceptBarterAvailable &&
                   IsNoCrimeAvailable &&
                   IsNoTradePenaltyAvailable &&
                   _isDropdownInitializationAvailable &&
                   IsCatalogDiscardWarningAvailable;
        }

        private static bool AllBattlePatchesAvailable()
        {
            return IsBattleInvulnerabilityAvailable &&
                   IsBattleNoDeathAvailable &&
                   IsBattleOneHitKillAvailable &&
                   IsBattleMassDefeatAvailable &&
                   IsBattleBlockPenetrationAvailable &&
                   IsBattleCleaveAvailable &&
                   IsBattleRangedReloadAvailable &&
                   IsBattleInfiniteAmmoAvailable &&
                   IsBattleSiegeAmmoAvailable &&
                   IsBattleStealthAvailable &&
                   IsPartyMoraleProtectionAvailable &&
                   IsNavalCampaignShipInvulnerabilityAvailable &&
                   IsNavalShipInvulnerabilityAvailable &&
                   IsNavalShipRamOneHitAvailable &&
                   IsNavalShipWeaponOneHitAvailable &&
                   IsNavalShipWeaponReloadAvailable &&
                   IsNavalShipPropulsionAvailable &&
                   IsNavalShipManeuverabilityAvailable &&
                   IsNavalShipSailHandlingAvailable &&
                   IsNavalAllUpgradePiecesAvailable;
        }

        private static void UpdateStatusMessage()
        {
            bool campaignAvailable =
                AllCampaignPatchesAvailable();

            if (!BattleInitializationAttempted)
            {
                StatusMessage = campaignAvailable
                    ? "Harmony загружен, отложенные читы ожидают инициализации"
                    : "Harmony загружен, некоторые функции недоступны";
            }
            else
            {
                bool battleAvailable =
                    AllBattlePatchesAvailable();

                StatusMessage =
                    campaignAvailable &&
                    battleAvailable &&
                    IsWandererInformationAvailable
                        ? "Harmony успешно загружен"
                        : "Harmony загружен, некоторые функции недоступны";
            }

            CheatLogger.Info(StatusMessage);
        }

        // Installation and rollback

        private static bool InstallGroup(
            string harmonyId,
            Action<Harmony> installer)
        {
            if (RegisteredHarmonyIds.Contains(harmonyId))
            {
                throw new InvalidOperationException(
                    "Duplicate Harmony group: " +
                    harmonyId);
            }

            RegisteredHarmonyIds.Add(harmonyId);

            try
            {
                Harmony harmony =
                    new Harmony(harmonyId);

                installer(harmony);

                CheatLogger.Info(
                    "Patch group installed: " +
                    harmonyId);

                return true;
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Patch group failed: " +
                    harmonyId,
                    exception);

                if (TryRollbackGroup(harmonyId))
                {
                    RegisteredHarmonyIds.Remove(harmonyId);

                    return false;
                }

                throw new InvalidOperationException(
                    "Patch group rollback failed: " +
                    harmonyId,
                    exception);
            }
        }

        private static bool TryRollbackGroup(
            string harmonyId)
        {
            try
            {
                Harmony harmony =
                    new Harmony(harmonyId);

                harmony.UnpatchAll(harmonyId);

                CheatLogger.Info(
                    "Patch group rolled back: " +
                    harmonyId);

                return true;
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Patch rollback failed: " +
                    harmonyId,
                    exception);

                return false;
            }
        }

        private static bool RollbackFrom(
            int startIndex)
        {
            bool rollbackSucceeded = true;

            for (int i = RegisteredHarmonyIds.Count - 1;
                 i >= startIndex;
                 i--)
            {
                string harmonyId =
                    RegisteredHarmonyIds[i];

                if (TryRollbackGroup(harmonyId))
                {
                    RegisteredHarmonyIds.RemoveAt(i);
                }
                else
                {
                    rollbackSucceeded = false;
                }
            }

            return rollbackSucceeded;
        }

        // Availability reset

        private static void ResetCampaignAvailability()
        {
            IsPlayerIllnessAvailable = false;
            IsSkillExperienceMultiplierAvailable = false;
            IsSmithingStaminaAvailable = false;
            IsSmithingMaterialsAvailable = false;
            IsSmithingPartsAvailable = false;
            IsSmithingWeaponStatsAvailable = false;

            IsFreeVotingAvailable = false;
            IsFreeProposalAvailable = false;
            IsAbsoluteSupportAvailable = false;
            IsKingdomActionCostsAvailable = false;
            IsArmyInfluenceAvailable = false;
            IsKingdomAffordabilityAvailable = false;
            IsDailyInfluenceAvailable = false;
            IsDailyGoldAvailable = false;

            IsSettlementFoodAvailable = false;
            IsSettlementLoyaltyAvailable = false;
            IsSettlementSecurityAvailable = false;
            IsSettlementProsperityAvailable = false;
            IsSettlementMilitiaAvailable = false;
            IsSettlementConstructionAvailable = false;
            IsSettlementTaxAvailable = false;

            IsClanPartyProtectionAvailable = false;
            IsClanVillageProtectionAvailable = false;

            IsPartyFoodConsumptionAvailable = false;
            IsPartySiegeConstructionAvailable = false;
            IsPartyEscapeLossesAvailable = false;
            IsPartyRecruitmentAvailable = false;
            IsPartyPrisonerEscapeAvailable = false;
            IsPersonalPrisonerStorageAvailable = false;
            IsPartyAutoBattleAvailable = false;
            IsPartyHideoutAvailable = false;

            IsMapTeleportAvailable = false;
            IsNoRelationLossAvailable = false;
            IsAlwaysPersuadeAvailable = false;
            IsAlwaysAcceptBarterAvailable = false;
            IsNoCrimeAvailable = false;
            IsNoTradePenaltyAvailable = false;
            IsWandererInformationAvailable = false;

            _isDropdownInitializationAvailable = false;
            IsCatalogDiscardWarningAvailable = false;
        }

        private static void ResetBattleAvailability()
        {
            IsBattleInvulnerabilityAvailable = false;
            IsBattleNoDeathAvailable = false;
            IsBattleOneHitKillAvailable = false;
            IsBattleMassDefeatAvailable = false;
            IsBattleBlockPenetrationAvailable = false;
            IsBattleCleaveAvailable = false;
            IsBattleRangedReloadAvailable = false;
            IsBattleInfiniteAmmoAvailable = false;
            IsBattleSiegeAmmoAvailable = false;
            IsBattleStealthAvailable = false;

            IsPartyMoraleProtectionAvailable = false;
            IsNavalCampaignShipInvulnerabilityAvailable = false;
            IsNavalShipInvulnerabilityAvailable = false;
            IsNavalShipRamOneHitAvailable = false;
            IsNavalShipWeaponOneHitAvailable = false;
            IsNavalShipWeaponReloadAvailable = false;
            IsNavalShipPropulsionAvailable = false;
            IsNavalShipManeuverabilityAvailable = false;
            IsNavalShipSailHandlingAvailable = false;
            IsNavalAllUpgradePiecesAvailable = false;
        }

        // Compatibility test

        private static bool RunCompatibilityTest()
        {
            MethodInfo original =
                AccessTools.DeclaredMethod(
                    typeof(PatchManager),
                    nameof(TestMethod));

            MethodInfo prefix =
                AccessTools.DeclaredMethod(
                    typeof(PatchManager),
                    nameof(TestPrefix));

            if (original == null || prefix == null)
                return false;

            try
            {
                _harmony.Patch(
                    original,
                    prefix: new HarmonyMethod(prefix));

                return TestMethod();
            }
            finally
            {
                _harmony.Unpatch(
                    original,
                    HarmonyPatchType.All,
                    HarmonyId);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TestMethod()
        {
            return false;
        }

        private static bool TestPrefix(
            ref bool __result)
        {
            __result = true;

            return false;
        }
    }
}