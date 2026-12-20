using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using HarmonyLib;

using CrownCheatV2.Core;
using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.ViewModelCollection.KingdomManagement.Policies;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class FreeProposalPatch
    {
        private const string SettingKey =
            CheatKeys.KingdomInfiniteInfluence;

        private static MethodInfo _originalProposalCost;
        private static MethodInfo _replacementProposalCost;

        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            _originalProposalCost = RequireMethod(
                typeof(KingdomDecision),
                "GetInfluenceCost",
                typeof(Clan));

            _replacementProposalCost = RequireMethod(
                typeof(FreeProposalPatch),
                nameof(GetProposalCost),
                typeof(KingdomDecision),
                typeof(Clan));

            MethodInfo addDecision = RequireMethod(
                typeof(TaleWorlds.CampaignSystem.Kingdom),
                "AddDecision",
                typeof(KingdomDecision),
                typeof(bool));

            MethodInfo transpiler = RequireMethod(
                typeof(FreeProposalPatch),
                nameof(ReplaceProposalCost),
                typeof(IEnumerable<CodeInstruction>));

            MethodInfo policySelection = RequireMethod(
                typeof(KingdomPoliciesVM),
                "OnPolicySelect",
                typeof(KingdomPolicyItemVM));

            MethodInfo refreshValues = RequireMethod(
                typeof(KingdomPoliciesVM),
                "RefreshValues");

            MethodInfo policyPrefix = RequireMethod(
                typeof(FreeProposalPatch),
                nameof(RefreshPolicyProposalPrice),
                typeof(KingdomPoliciesVM));

            harmony.Patch(
                addDecision,
                transpiler: new HarmonyMethod(transpiler));

            harmony.Patch(
                policySelection,
                prefix: new HarmonyMethod(policyPrefix));

            harmony.Patch(
                refreshValues,
                prefix: new HarmonyMethod(policyPrefix));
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
                && playerClan.Kingdom != null
                && clan == playerClan;
        }

        // ==========================================
        // СТОИМОСТЬ ПРЕДЛОЖЕНИЯ
        // ==========================================

        private static int GetProposalCost(
            KingdomDecision decision,
            Clan clan)
        {
            if (ShouldBeFree(clan) &&
                decision != null &&
                decision.ProposerClan == clan &&
                decision.Kingdom == clan.Kingdom)
            {
                return 0;
            }

            return decision.GetInfluenceCost(clan);
        }

        // ==========================================
        // ЗАМЕНА СТОИМОСТИ ПРЕДЛОЖЕНИЯ
        // ==========================================

        private static IEnumerable<CodeInstruction> ReplaceProposalCost(
            IEnumerable<CodeInstruction> instructions)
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

                if (!calledMethod.Equals(_originalProposalCost))
                    continue;

                instruction.opcode = OpCodes.Call;
                instruction.operand = _replacementProposalCost;

                replacements++;
            }

            if (replacements != 1)
            {
                throw new InvalidOperationException(
                    "Kingdom.AddDecision IL mismatch. " +
                    "Expected: 1, found: " + replacements);
            }

            return result;
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СТОИМОСТИ ЗАКОНОВ
        // ==========================================

        private static void RefreshPolicyProposalPrice(
            KingdomPoliciesVM __instance)
        {
            if (__instance == null ||
                Campaign.Current == null)
            {
                return;
            }

            Clan playerClan = Clan.PlayerClan;

            if (playerClan == null ||
                playerClan.Kingdom == null)
            {
                return;
            }

            if (ShouldBeFree(playerClan))
            {
                __instance.ProposalAndDisavowalCost = 0;

                return;
            }

            __instance.ProposalAndDisavowalCost =
                Campaign.Current.Models.DiplomacyModel
                    .GetInfluenceCostOfPolicyProposalAndDisavowal(
                        playerClan);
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