using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace CrownCheatV2.Logic.Patches.ClanProtection
{
    internal static class ClanVillageProtectionPatch
    {
        internal const string SettingKey =
            CheatKeys.ClanVillagesSafe;

        internal static void Install(Harmony harmony)
        {
            Type militaryBehaviorType =
                typeof(MobileParty).Assembly.GetType(
                    "TaleWorlds.CampaignSystem." +
                    "CampaignBehaviors.AiBehaviors." +
                    "AiMilitaryBehavior");

            if (militaryBehaviorType == null)
            {
                throw new TypeLoadException(
                    "AiMilitaryBehavior");
            }

            MethodInfo targetSelection = RequireMethod(
                militaryBehaviorType,
                "CalculateMilitaryBehaviorForSettlement",
                typeof(Settlement),
                typeof(Army.ArmyTypes),
                typeof(AiBehavior),
                typeof(PartyThinkParams),
                typeof(float),
                typeof(float),
                typeof(float),
                typeof(float));

            MethodInfo settlementEncounter = RequireMethod(
                typeof(EncounterManager),
                "StartSettlementEncounter",
                typeof(MobileParty),
                typeof(Settlement));

            MethodInfo selectionPrefix = RequireMethod(
                typeof(ClanVillageProtectionPatch),
                nameof(TargetSelectionPrefix),
                typeof(Settlement),
                typeof(Army.ArmyTypes),
                typeof(PartyThinkParams));

            MethodInfo encounterPrefix = RequireMethod(
                typeof(ClanVillageProtectionPatch),
                nameof(SettlementEncounterPrefix),
                typeof(MobileParty),
                typeof(Settlement));

            harmony.Patch(
                targetSelection,
                prefix: new HarmonyMethod(selectionPrefix));

            harmony.Patch(
                settlementEncounter,
                prefix: new HarmonyMethod(encounterPrefix));
        }

        // ==========================================
        // ПРОВЕРКА ЗАЩИТЫ ДЕРЕВНИ
        // ==========================================

        private static bool IsProtectedVillage(
            Settlement settlement)
        {
            if (!CheatSettings.Get(SettingKey))
                return false;

            if (Campaign.Current == null ||
                settlement == null ||
                !settlement.IsVillage)
            {
                return false;
            }

            Clan playerClan = Clan.PlayerClan;

            return playerClan != null &&
                   settlement.OwnerClan == playerClan;
        }

        // ==========================================
        // ПРОВЕРКА ВРАЖДЕБНОСТИ
        // ==========================================

        private static bool IsHostileParty(
            MobileParty party,
            Settlement settlement)
        {
            if (party == null ||
                settlement == null ||
                !party.IsActive)
            {
                return false;
            }

            if (party == MobileParty.MainParty)
                return false;

            if (party.ActualClan == Clan.PlayerClan)
                return false;

            IFaction attackerFaction = party.MapFaction;
            IFaction defenderFaction = settlement.MapFaction;

            if (attackerFaction == null ||
                defenderFaction == null ||
                attackerFaction == defenderFaction)
            {
                return false;
            }

            if (attackerFaction.IsBanditFaction)
                return true;

            return FactionManager.IsAtWarAgainstFaction(
                attackerFaction,
                defenderFaction);
        }

        // ==========================================
        // ИСКЛЮЧЕНИЕ ДЕРЕВНИ ИЗ ЦЕЛЕЙ НАБЕГА
        // ==========================================

        private static bool TargetSelectionPrefix(
            Settlement __0,
            Army.ArmyTypes __1,
            PartyThinkParams __3)
        {
            if (__1 != Army.ArmyTypes.Raider)
                return true;

            if (!IsProtectedVillage(__0))
                return true;

            if (__3 == null)
                return true;

            MobileParty party = __3.MobilePartyOf;

            return !IsHostileParty(party, __0);
        }

        // ==========================================
        // БЛОКИРОВКА НАЧАЛА НОВОГО НАБЕГА
        // ==========================================

        private static bool SettlementEncounterPrefix(
            MobileParty __0,
            Settlement __1)
        {
            if (!IsProtectedVillage(__1))
                return true;

            if (!IsHostileParty(__0, __1))
                return true;

            // Не прерываем уже начатые сражения.
            if (__0.MapEvent != null ||
                __1.Party == null ||
                __1.Party.MapEvent != null)
            {
                return true;
            }

            // Блокируем только попытку набега.
            // Остальные взаимодействия остаются ванильными.
            if (__0.ShortTermBehavior != AiBehavior.RaidSettlement)
                return true;

            if (__0.ShortTermTargetSettlement != __1)
                return true;

            return false;
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo RequireMethod(
            Type type,
            string name,
            params Type[] parameters)
        {
            MethodInfo method = AccessTools.DeclaredMethod(
                type,
                name,
                parameters);

            if (method == null)
            {
                throw new MissingMethodException(
                    type.FullName,
                    name);
            }

            return method;
        }
    }
}