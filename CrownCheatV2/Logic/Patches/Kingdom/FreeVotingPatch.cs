using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Decisions;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Decisions.ItemTypes;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class FreeVotingPatch
    {
        private const string SettingKey =
            CheatKeys.KingdomInfiniteInfluence;

        private static MethodInfo _originalUICost;
        private static MethodInfo _originalVotingCost;

        private static MethodInfo _replacementUICost;
        private static MethodInfo _replacementVotingCost;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            _originalUICost = RequireMethod(
                typeof(KingdomElection),
                "GetInfluenceCostOfOutcome",
                typeof(DecisionOutcome),
                typeof(Clan),
                typeof(Supporter.SupportWeights));

            _originalVotingCost = RequireMethod(
                typeof(KingdomDecision),
                "GetInfluenceCost",
                typeof(DecisionOutcome),
                typeof(Clan),
                typeof(Supporter.SupportWeights));

            _replacementUICost = RequireMethod(
                typeof(FreeVotingPatch),
                nameof(GetUICost),
                typeof(KingdomElection),
                typeof(DecisionOutcome),
                typeof(Clan),
                typeof(Supporter.SupportWeights));

            _replacementVotingCost = RequireMethod(
                typeof(FreeVotingPatch),
                nameof(GetVotingCost),
                typeof(KingdomDecision),
                typeof(DecisionOutcome),
                typeof(Clan),
                typeof(Supporter.SupportWeights));

            MethodInfo transpiler = RequireMethod(
                typeof(FreeVotingPatch),
                nameof(ReplaceVotingCosts),
                typeof(IEnumerable<CodeInstruction>),
                typeof(MethodBase));

            MethodInfo[] targets =
            {
                RequireMethod(
                    typeof(DecisionOptionVM),
                    "RefreshSupportOptionEnabled"),

                RequireMethod(
                    typeof(DecisionOptionVM),
                    "RefreshCanChooseOption"),

                RequireMethod(
                    typeof(DecisionItemBaseVM),
                    "get__currentInfluenceCost"),

                RequireMethod(
                    typeof(KingdomElection),
                    "HandleInfluenceCosts")
            };

            foreach (MethodInfo target in targets)
            {
                harmony.Patch(
                    target,
                    transpiler: new HarmonyMethod(transpiler));
            }
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОСТИ ЧИТА
        // ==========================================

        private static bool ShouldBeFree(Clan clan)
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
                && clan == playerClan;
        }

        // ==========================================
        // СТОИМОСТЬ ГОЛОСОВАНИЯ
        // ==========================================

        private static int GetUICost(
            KingdomElection election,
            DecisionOutcome outcome,
            Clan clan,
            Supporter.SupportWeights weight)
        {
            if (ShouldBeFree(clan))
                return 0;

            return election.GetInfluenceCostOfOutcome(
                outcome,
                clan,
                weight);
        }

        private static int GetVotingCost(
            KingdomDecision decision,
            DecisionOutcome outcome,
            Clan clan,
            Supporter.SupportWeights weight)
        {
            if (ShouldBeFree(clan))
                return 0;

            return decision.GetInfluenceCost(
                outcome,
                clan,
                weight);
        }

        // ==========================================
        // ЗАМЕНА ВЫЗОВОВ ИГРОВЫХ МЕТОДОВ
        // ==========================================

        private static IEnumerable<CodeInstruction> ReplaceVotingCosts(
            IEnumerable<CodeInstruction> instructions,
            MethodBase original)
        {
            List<CodeInstruction> result =
                new List<CodeInstruction>(instructions);

            int replacements = 0;

            foreach (CodeInstruction instruction in result)
            {
                if (instruction.opcode != OpCodes.Call &&
                    instruction.opcode != OpCodes.Callvirt)
                {
                    continue;
                }

                MethodInfo calledMethod =
                    instruction.operand as MethodInfo;

                if (calledMethod == null)
                    continue;

                if (calledMethod.Equals(_originalUICost))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = _replacementUICost;

                    replacements++;
                }
                else if (calledMethod.Equals(_originalVotingCost))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = _replacementVotingCost;

                    replacements++;
                }
            }

            int expected;

            switch (original.Name)
            {
                case "RefreshSupportOptionEnabled":
                    expected = 3;
                    break;

                case "RefreshCanChooseOption":
                    expected = 2;
                    break;

                case "get__currentInfluenceCost":
                    expected = 1;
                    break;

                case "HandleInfluenceCosts":
                    expected = 1;
                    break;

                default:
                    throw new InvalidOperationException(
                        "Unexpected voting method: " +
                        original.Name);
            }

            if (replacements != expected)
            {
                throw new InvalidOperationException(
                    "Voting IL mismatch in " +
                    original.Name +
                    ". Expected: " + expected +
                    ", found: " + replacements);
            }

            return result;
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