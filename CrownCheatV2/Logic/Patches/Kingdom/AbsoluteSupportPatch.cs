using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.Library;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class AbsoluteSupportPatch
    {
        private const string SettingKey =
            CheatKeys.KingdomAbsoluteSupport;

        private static Action<DecisionOutcome, float>
            _setTotalSupportPoints;

        private static Action<DecisionOutcome, float>
            _setWinChance;

        internal static void Install(Harmony harmony)
        {
            MethodInfo determineSupport = AccessTools.DeclaredMethod(
                typeof(KingdomElection),
                "DetermineOfficialSupport",
                Type.EmptyTypes);

            MethodInfo getAiChoice = AccessTools.DeclaredMethod(
                typeof(KingdomElection),
                "GetAiChoice",
                new[]
                {
                    typeof(MBReadOnlyList<DecisionOutcome>)
                });

            if (determineSupport == null)
            {
                throw new MissingMethodException(
                    typeof(KingdomElection).FullName,
                    "DetermineOfficialSupport");
            }

            if (getAiChoice == null)
            {
                throw new MissingMethodException(
                    typeof(KingdomElection).FullName,
                    "GetAiChoice");
            }

            ValidateField(
                "_decision",
                typeof(KingdomDecision));

            ValidateField(
                "_chooser",
                typeof(Clan));

            ValidateField(
                "_hasPlayerVoted",
                typeof(bool));

            ValidateField(
                "_ignorePlayerSupport",
                typeof(bool));

            _setTotalSupportPoints = CreateSetter(
                nameof(DecisionOutcome.TotalSupportPoints));

            _setWinChance = CreateSetter(
                nameof(DecisionOutcome.WinChance));

            MethodInfo supportPostfix = AccessTools.DeclaredMethod(
                typeof(AbsoluteSupportPatch),
                nameof(DetermineSupportPostfix));

            MethodInfo choicePostfix = AccessTools.DeclaredMethod(
                typeof(AbsoluteSupportPatch),
                nameof(ForcePlayerChoice));

            if (supportPostfix == null || choicePostfix == null)
            {
                throw new InvalidOperationException(
                    "Absolute support patch methods not found.");
            }

            harmony.Patch(
                determineSupport,
                postfix: new HarmonyMethod(supportPostfix));

            harmony.Patch(
                getAiChoice,
                postfix: new HarmonyMethod(choicePostfix));
        }

        private static void DetermineSupportPostfix(
            KingdomElection __instance,
            KingdomDecision ____decision,
            Clan ____chooser,
            bool ____hasPlayerVoted,
            bool ____ignorePlayerSupport)
        {
            GetBoostedPlayerChoice(
                __instance,
                __instance.PossibleOutcomes,
                ____decision,
                ____chooser,
                ____hasPlayerVoted,
                ____ignorePlayerSupport);
        }

        private static void ForcePlayerChoice(
            KingdomElection __instance,
            MBReadOnlyList<DecisionOutcome> __0,
            KingdomDecision ____decision,
            Clan ____chooser,
            bool ____hasPlayerVoted,
            bool ____ignorePlayerSupport,
            ref DecisionOutcome __result)
        {
            DecisionOutcome playerChoice =
                GetBoostedPlayerChoice(
                    __instance,
                    __0,
                    ____decision,
                    ____chooser,
                    ____hasPlayerVoted,
                    ____ignorePlayerSupport);

            if (playerChoice != null)
            {
                __result = playerChoice;
            }
        }

        private static DecisionOutcome GetBoostedPlayerChoice(
            KingdomElection election,
            MBReadOnlyList<DecisionOutcome> outcomes,
            KingdomDecision decision,
            Clan chooser,
            bool hasPlayerVoted,
            bool ignorePlayerSupport)
        {
            if (!CheatSettings.Get(SettingKey))
                return null;

            if (Campaign.Current == null)
                return null;

            Clan playerClan = Clan.PlayerClan;

            if (playerClan == null ||
                playerClan.Kingdom == null)
            {
                return null;
            }

            if (decision == null ||
                decision.Kingdom != playerClan.Kingdom)
            {
                return null;
            }

            if (!hasPlayerVoted || ignorePlayerSupport)
                return null;

            if (chooser == null || chooser == playerClan)
                return null;

            if (election.IsCancelled)
                return null;

            if (outcomes == null || outcomes.Count == 0)
                return null;

            DecisionOutcome playerChoice = null;

            foreach (DecisionOutcome outcome in outcomes)
            {
                if (outcome == null ||
                    outcome.SupporterList == null)
                {
                    continue;
                }

                foreach (Supporter supporter in outcome.SupporterList)
                {
                    if (supporter == null ||
                        supporter.Clan != playerClan)
                    {
                        continue;
                    }

                    if (!IsActiveSupport(supporter.SupportWeight))
                        continue;

                    if (playerChoice != null &&
                        playerChoice != outcome)
                    {
                        return null;
                    }

                    playerChoice = outcome;
                }
            }

            if (playerChoice == null)
                return null;

            if (!BoostSupport(playerChoice, outcomes))
                return null;

            return playerChoice;
        }

        private static bool IsActiveSupport(
            Supporter.SupportWeights weight)
        {
            return weight == Supporter.SupportWeights.SlightlyFavor
                || weight == Supporter.SupportWeights.StronglyFavor
                || weight == Supporter.SupportWeights.FullyPush;
        }

        private static bool BoostSupport(
            DecisionOutcome playerChoice,
            MBReadOnlyList<DecisionOutcome> outcomes)
        {
            double opposingSupport = 0d;

            foreach (DecisionOutcome outcome in outcomes)
            {
                if (outcome == null)
                    return false;

                float points = outcome.TotalSupportPoints;

                if (float.IsNaN(points) ||
                    float.IsInfinity(points) ||
                    points < 0f)
                {
                    return false;
                }

                if (outcome != playerChoice)
                {
                    opposingSupport += points;
                }
            }

            double boostedSupport = Math.Max(
                playerChoice.TotalSupportPoints,
                opposingSupport * 10d + 10d);

            if (boostedSupport > float.MaxValue)
                return false;

            float newSupport = (float)boostedSupport;

            double totalSupport =
                opposingSupport + newSupport + 0.001d;

            _setTotalSupportPoints(
                playerChoice,
                newSupport);

            foreach (DecisionOutcome outcome in outcomes)
            {
                float winChance = (float)(
                    outcome.TotalSupportPoints /
                    totalSupport);

                _setWinChance(outcome, winChance);
            }

            return true;
        }

        private static void ValidateField(
            string name,
            Type expectedType)
        {
            FieldInfo field = AccessTools.Field(
                typeof(KingdomElection),
                name);

            if (field == null ||
                field.FieldType != expectedType)
            {
                throw new MissingFieldException(
                    typeof(KingdomElection).FullName,
                    name);
            }
        }

        private static Action<DecisionOutcome, float> CreateSetter(
            string propertyName)
        {
            PropertyInfo property =
                typeof(DecisionOutcome).GetProperty(
                    propertyName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);

            MethodInfo setter = property != null
                ? property.GetSetMethod(true)
                : null;

            if (setter == null)
            {
                throw new MissingMethodException(
                    typeof(DecisionOutcome).FullName,
                    "set_" + propertyName);
            }

            return (Action<DecisionOutcome, float>)
                Delegate.CreateDelegate(
                    typeof(Action<DecisionOutcome, float>),
                    setter);
        }
    }
}