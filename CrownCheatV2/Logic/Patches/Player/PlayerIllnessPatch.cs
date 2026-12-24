using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;

namespace CrownCheatV2.Logic.Patches.Player
{
    internal static class PlayerIllnessPatch
    {
        public const string SettingKey =
            CheatKeys.PlayerNoFatalIllness;

        internal static void Install(Harmony harmony)
        {
            MethodInfo isItTimeOfDeath = RequireMethod(
                typeof(AgingCampaignBehavior),
                "IsItTimeOfDeath",
                typeof(Hero));

            MethodInfo dailyTickHero = RequireMethod(
                typeof(AgingCampaignBehavior),
                "DailyTickHero",
                typeof(Hero));

            if (isItTimeOfDeath.ReturnType != typeof(void) ||
                dailyTickHero.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected aging method return type.");
            }

            harmony.Patch(
                isItTimeOfDeath,
                prefix: new HarmonyMethod(
                    RequireMethod(
                        typeof(PlayerIllnessPatch),
                        nameof(IsItTimeOfDeathPrefix),
                        typeof(Hero))));

            harmony.Patch(
                dailyTickHero,
                prefix: new HarmonyMethod(
                    RequireMethod(
                        typeof(PlayerIllnessPatch),
                        nameof(DailyTickHeroPrefix),
                        typeof(Hero))));
        }

        private static bool IsPlayerHero(Hero hero)
        {
            return Campaign.Current != null &&
                   hero != null &&
                   hero == Hero.MainHero &&
                   hero.IsAlive;
        }

        private static bool IsItTimeOfDeathPrefix(
            Hero hero)
        {
            if (!IsPlayerHero(hero))
                return !ClanAgeProtection.IsNoOldAgeDeath(hero);

            if (!CheatSettings.Get(SettingKey))
                return true;

            return false;
        }

        private static void DailyTickHeroPrefix(
            Hero hero)
        {
            if (!IsPlayerHero(hero))
            {
                ClanAgeProtection.RefreshAge(hero);
                return;
            }

            PlayerAgeBehavior ageBehavior =
                PlayerAgeBehavior.GetCurrent();

            if (ageBehavior != null)
            {
                ageBehavior.RefreshAge();
            }

            ClearExistingIllness();
        }

        internal static void ClearExistingIllness()
        {
            if (!CheatSettings.Get(SettingKey))
                return;

            Campaign campaign = Campaign.Current;

            if (campaign == null)
                return;

            Hero hero = Hero.MainHero;

            if (hero == null ||
                !hero.IsAlive)
            {
                return;
            }

            if (campaign.MainHeroIllDays != -1)
            {
                campaign.MainHeroIllDays = -1;
            }
        }
    }
}