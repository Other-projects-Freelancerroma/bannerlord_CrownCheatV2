using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.BarterSystem;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class AlwaysAcceptBarterPatch
    {
        internal static void Install(Harmony harmony)
        {
            MethodInfo target =
                RequireNamedMethod(
                    typeof(BarterManager),
                    "IsOfferAcceptable");

            harmony.Patch(
                target,
                postfix: CreatePatch(
                    typeof(AlwaysAcceptBarterPatch),
                    nameof(OfferAcceptablePostfix)));
        }

        private static void OfferAcceptablePostfix(
            BarterData __0,
            ref bool __result)
        {
            if (__result ||
                !CheatSettings.Get(CheatKeys.GlobalAlwaysAcceptBarter))
            {
                return;
            }

            if (Campaign.Current == null ||
                __0 == null ||
                __0.IsAiBarter)
            {
                return;
            }

            Hero mainHero = Hero.MainHero;

            if (mainHero == null)
                return;

            // Только бартер с участием главного героя.

            if (__0.OffererHero != mainHero &&
                __0.OtherHero != mainHero)
            {
                return;
            }

            // Ванильный расчёт стоимости уже выполнен.
            // Меняем только согласие на сделку.
            // Пустой обмен по-прежнему блокируется самим меню.

            __result = true;
        }
    }
}