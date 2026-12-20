using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.ArmyManagement;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Armies;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Clans;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Decisions;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Policies;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Settlements;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class KingdomAffordabilityPatch
    {
        private const string SettingKey =
            CheatKeys.KingdomInfiniteInfluence;

        private static readonly Dictionary<MethodBase, int> Targets =
            new Dictionary<MethodBase, int>();

        private static MethodInfo _originalInfluenceGetter;
        private static MethodInfo _effectiveInfluenceGetter;
        private static MethodInfo _effectiveArmyInfluence;
        private static MethodInfo _effectiveSupportInfluence;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            Targets.Clear();

            _originalInfluenceGetter = RequireMethod(
                typeof(Clan),
                "get_Influence");

            _effectiveInfluenceGetter = RequireMethod(
                typeof(KingdomAffordabilityPatch),
                nameof(GetEffectiveInfluence));

            _effectiveArmyInfluence = RequireMethod(
                typeof(KingdomAffordabilityPatch),
                nameof(GetEffectiveArmyInfluence));

            _effectiveSupportInfluence = RequireMethod(
                typeof(KingdomAffordabilityPatch),
                nameof(GetEffectiveSupportInfluence));

            // ======================================
            // ГОЛОСОВАНИЯ
            // ======================================

            AddTarget(
                typeof(DecisionOptionVM),
                "RefreshSupportOptionEnabled",
                3);

            AddTarget(
                typeof(DecisionOptionVM),
                "RefreshCanChooseOption",
                2);

            // ======================================
            // ЗАКОНЫ
            // ======================================

            AddTarget(
                typeof(KingdomPoliciesVM),
                "GetCanProposeOrDisavowPolicyWithReason",
                1);

            // ======================================
            // ВЛАДЕНИЯ
            // ======================================

            AddTarget(
                typeof(KingdomSettlementVM),
                "GetCanAnnexSettlementWithReason",
                1);

            AddTarget(
                typeof(KingdomSettlementVM),
                "ExecuteAnnex",
                1);

            // ======================================
            // КЛАНЫ
            // ======================================

            AddTarget(
                typeof(KingdomClanVM),
                "GetCanSupportCurrentClanWithReason",
                1);

            AddTarget(
                typeof(KingdomClanVM),
                "GetCanExpelCurrentClanWithReason",
                1);

            AddTarget(
                typeof(KingdomClanVM),
                "ExecuteSupport",
                1);

            AddTarget(
                typeof(KingdomClanVM),
                "ExecuteExpelCurrentClan",
                1);

            AddTarget(
                typeof(Clan),
                "OnSupportedByClan",
                1);

            // ======================================
            // РОСПУСК АРМИЙ
            // ======================================

            AddTarget(
                typeof(KingdomArmyVM),
                "GetCanDisbandCurrentArmyWithReason",
                1);

            AddTarget(
                typeof(KingdomArmyVM),
                "ExecuteDisbandCurrentArmy",
                1);

            AddTarget(
                typeof(KingdomArmyVM),
                "DisbandCurrentArmy",
                1);

            // ======================================
            // УПРАВЛЕНИЕ АРМИЕЙ
            // ======================================

            AddTarget(
                typeof(ArmyManagementVM),
                "OnRefresh",
                2);

            AddTarget(
                typeof(ArmyManagementVM),
                "set_TotalCost",
                1);

            AddTarget(
                typeof(Army),
                "BoostCohesionWithInfluence",
                1);

            // ======================================
            // ПРИГЛАШЕНИЕ ЧЕРЕЗ ДИАЛОГ
            // ======================================

            AddTarget(
                typeof(LordConversationsCampaignBehavior),
                "player_ask_to_join_players_army_on_clickable_condition",
                1);

            // ======================================
            // РЕГИСТРАЦИЯ ПАТЧЕЙ
            // ======================================

            MethodInfo transpiler = RequireMethod(
                typeof(KingdomAffordabilityPatch),
                nameof(ReplaceAffordabilityChecks));

            foreach (MethodBase target in Targets.Keys)
            {
                harmony.Patch(
                    target,
                    transpiler: new HarmonyMethod(transpiler));
            }
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОСТИ ЧИТА
        // ==========================================

        private static bool IsEnabledFor(Clan clan)
        {
            if (!PatchManager.IsInfiniteInfluenceAvailable ||
                !CheatSettings.Get(SettingKey))
            {
                return false;
            }

            if (Campaign.Current == null)
                return false;

            Clan playerClan = Clan.PlayerClan;

            return playerClan != null
                && playerClan.Kingdom != null
                && clan == playerClan;
        }

        // ==========================================
        // ПРОВЕРКА ДОСТУПНОСТИ ДЕЙСТВИЯ
        // ==========================================

        private static float GetEffectiveInfluence(Clan clan)
        {
            float influence = clan.Influence;

            if (!IsEnabledFor(clan))
                return influence;

            return Math.Max(0f, influence);
        }

        // ==========================================
        // ПРОВЕРКА ПОВЫШЕНИЯ СПЛОЧЁННОСТИ
        // ==========================================

        private static float GetEffectiveArmyInfluence(
            float influence,
            Army army)
        {
            if (army == null ||
                MobileParty.MainParty == null ||
                army.LeaderParty != MobileParty.MainParty)
            {
                return influence;
            }

            if (!IsEnabledFor(Clan.PlayerClan))
                return influence;

            return Math.Max(0f, influence);
        }

        // ==========================================
        // ПРОВЕРКА ПОДДЕРЖКИ ДРУГОГО КЛАНА
        // ==========================================

        private static float GetEffectiveSupportInfluence(
            float influence,
            Clan receivingClan,
            Clan supportingClan)
        {
            if (!IsEnabledFor(supportingClan))
                return influence;

            if (receivingClan == null ||
                receivingClan == supportingClan ||
                receivingClan.Kingdom != supportingClan.Kingdom)
            {
                return influence;
            }

            return Math.Max(0f, influence);
        }

        // ==========================================
        // ЗАМЕНА КОНКРЕТНЫХ ПРОВЕРОК ВЛИЯНИЯ
        // ==========================================

        private static IEnumerable<CodeInstruction>
            ReplaceAffordabilityChecks(
                IEnumerable<CodeInstruction> instructions,
                MethodBase original)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>();

            int found = 0;
            int replacements = 0;

            bool isArmyRefresh =
                original.DeclaringType == typeof(ArmyManagementVM) &&
                original.Name == "OnRefresh";

            bool isCohesionBoost =
                original.DeclaringType == typeof(Army) &&
                original.Name == "BoostCohesionWithInfluence";

            bool isClanSupport =
                original.DeclaringType == typeof(Clan) &&
                original.Name == "OnSupportedByClan";

            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode != OpCodes.Call &&
                    instruction.opcode != OpCodes.Callvirt)
                {
                    result.Add(instruction);

                    continue;
                }

                MethodInfo calledMethod =
                    instruction.operand as MethodInfo;

                if (calledMethod == null ||
                    !calledMethod.Equals(_originalInfluenceGetter))
                {
                    result.Add(instruction);

                    continue;
                }

                found++;

                // Первое чтение влияния в OnRefresh
                // используется для отображения баланса.
                // Его не изменяем.

                if (isArmyRefresh && found == 1)
                {
                    result.Add(instruction);

                    continue;
                }

                // Фактическое повышение сплочённости.

                if (isCohesionBoost)
                {
                    result.Add(instruction);

                    result.Add(
                        new CodeInstruction(OpCodes.Ldarg_0));

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Call,
                            _effectiveArmyInfluence));
                }

                // Фактическая поддержка другого клана.

                else if (isClanSupport)
                {
                    result.Add(instruction);

                    result.Add(
                        new CodeInstruction(OpCodes.Ldarg_0));

                    result.Add(
                        new CodeInstruction(OpCodes.Ldarg_1));

                    result.Add(
                        new CodeInstruction(
                            OpCodes.Call,
                            _effectiveSupportInfluence));
                }

                // Остальные проверки интерфейса.

                else
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand =
                        _effectiveInfluenceGetter;

                    result.Add(instruction);
                }

                replacements++;
            }

            int expected;

            if (!Targets.TryGetValue(original, out expected))
            {
                throw new InvalidOperationException(
                    "Unknown affordability method: " +
                    original.Name);
            }

            int expectedReplacements = isArmyRefresh
                ? expected - 1
                : expected;

            if (found != expected ||
                replacements != expectedReplacements)
            {
                throw new InvalidOperationException(
                    "Kingdom affordability IL mismatch in " +
                    original.DeclaringType.FullName +
                    "." + original.Name +
                    ". Expected calls: " + expected +
                    ", found: " + found +
                    ". Expected replacements: " +
                    expectedReplacements +
                    ", performed: " + replacements);
            }

            return result;
        }

        // ==========================================
        // ДОБАВЛЕНИЕ МЕТОДА ДЛЯ ПАТЧА
        // ==========================================

        private static void AddTarget(
            Type type,
            string name,
            int expectedCalls)
        {
            MethodInfo method = RequireMethod(
                type,
                name);

            Targets.Add(method, expectedCalls);
        }

        // ==========================================
        // ПРОВЕРКА ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static MethodInfo RequireMethod(
            Type type,
            string name)
        {
            MethodInfo method =
                AccessTools.DeclaredMethod(type, name);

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