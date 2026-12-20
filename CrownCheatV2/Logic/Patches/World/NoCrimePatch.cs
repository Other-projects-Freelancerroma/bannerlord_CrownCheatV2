using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class NoCrimePatch
    {
        public const string SettingKey =
            CheatKeys.GlobalNoCrime;

        internal static void Install(Harmony harmony)
        {
            MethodInfo original =
                AccessTools.DeclaredMethod(
                    typeof(ChangeCrimeRatingAction),
                    "ApplyInternal",
                    new[]
                    {
                        typeof(IFaction),
                        typeof(float),
                        typeof(bool)
                    });

            MethodInfo prefix =
                AccessTools.DeclaredMethod(
                    typeof(NoCrimePatch),
                    nameof(PreventCrimeIncrease));

            if (original == null ||
                prefix == null)
            {
                throw new InvalidOperationException(
                    "Crime rating protection compatibility check failed.");
            }

            harmony.Patch(
                original,
                prefix: new HarmonyMethod(prefix));
        }

        // ==========================================
        // ПРЕДОТВРАЩЕНИЕ РОСТА ПРЕСТУПНОСТИ
        // ==========================================

        private static bool PreventCrimeIncrease(
            IFaction __0,
            float __1)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                __0 == null ||
                !CheatSettings.Get(SettingKey))
            {
                return true;
            }

            // Запрещаем только увеличение рейтинга.
            //
            // Естественное снижение, выплата штрафов
            // и ручной сброс работают по правилам игры.

            return __1 <= 0f;
        }
    }
}