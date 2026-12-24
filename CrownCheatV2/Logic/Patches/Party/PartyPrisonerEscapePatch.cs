using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyPrisonerEscapePatch
    {
        internal static void Install(Harmony harmony)
        {
            MethodInfo dailyHeroTick =
                RequireMethod(
                    typeof(PrisonerReleaseCampaignBehavior),
                    "DailyHeroTick",
                    typeof(Hero));

            MethodInfo hourlyPartyTick =
                RequireMethod(
                    typeof(PrisonerReleaseCampaignBehavior),
                    "HourlyPartyTick",
                    typeof(MobileParty));

            harmony.Patch(
                dailyHeroTick,
                prefix: CreatePatch(
                    typeof(PartyPrisonerEscapePatch),
                    nameof(DailyHeroTickPrefix)));

            harmony.Patch(
                hourlyPartyTick,
                prefix: CreatePatch(
                    typeof(PartyPrisonerEscapePatch),
                    nameof(HourlyPartyTickPrefix)));
        }

        // Ежедневный случайный побег пленного героя.
        private static bool DailyHeroTickPrefix(Hero __0)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                __0 == null ||
                __0 == Hero.MainHero ||
                !__0.IsPrisoner)
            {
                return true;
            }

            PartyBase captor = __0.PartyBelongedToAsPrisoner;

            if (!IsProtectedCaptor(captor))
                return true;

            return !CheatSettings.Get(CheatKeys.PartyNoPrisonerEscape);
        }

        // Побег из личного отряда при превышении лимита пленников.
        private static bool HourlyPartyTickPrefix(MobileParty __0)
        {
            if (Campaign.Current == null ||
                __0 == null ||
                __0 != MobileParty.MainParty)
            {
                return true;
            }

            return !CheatSettings.Get(CheatKeys.PartyNoPrisonerEscape);
        }

        private static bool IsProtectedCaptor(PartyBase captor)
        {
            if (captor == null)
                return false;

            // Только личный отряд ГГ, не отряды спутников.
            if (captor == MobileParty.MainParty?.Party)
                return true;

            // Только собственные темницы городов и замков.
            if (!captor.IsSettlement)
                return false;

            Settlement settlement = captor.Settlement;
            Clan playerClan = Clan.PlayerClan;

            return settlement != null &&
                   playerClan != null &&
                   settlement.OwnerClan == playerClan &&
                   (settlement.IsTown || settlement.IsCastle);
        }
    }
}
