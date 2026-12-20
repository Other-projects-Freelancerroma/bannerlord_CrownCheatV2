using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.CampaignSystem.GameComponents;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class AlwaysPersuadePatch
    {
        public const string SettingKey =
            CheatKeys.GlobalAlwaysPersuade;

        internal static void Install(Harmony harmony)
        {
            Type floatReference =
                typeof(float).MakeByRefType();

            MethodInfo original =
                AccessTools.DeclaredMethod(
                    typeof(DefaultPersuasionModel),
                    "GetChances",
                    new[]
                    {
                        typeof(PersuasionOptionArgs),
                        floatReference,
                        floatReference,
                        floatReference,
                        floatReference,
                        typeof(float)
                    });

            MethodInfo postfix =
                AccessTools.DeclaredMethod(
                    typeof(AlwaysPersuadePatch),
                    nameof(GetChancesPostfix));

            if (original == null ||
                postfix == null)
            {
                throw new InvalidOperationException(
                    "Persuasion compatibility check failed.");
            }

            harmony.Patch(
                original,
                postfix: new HarmonyMethod(postfix));
        }

        private static void GetChancesPostfix(
            PersuasionOptionArgs __0,
            ref float __1,
            ref float __2,
            ref float __3,
            ref float __4)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                __0 == null ||
                !CheatSettings.Get(SettingKey))
            {
                return;
            }

            bool givesCriticalSuccess =
                __0.GivesCriticalSuccess;

            // Обычный успех.

            __1 = givesCriticalSuccess
                ? 0f
                : 1f;

            // Критический успех.

            __2 = givesCriticalSuccess
                ? 1f
                : 0f;

            // Критическая неудача.

            __3 = 0f;

            // Обычная неудача.

            __4 = 0f;
        }
    }
}