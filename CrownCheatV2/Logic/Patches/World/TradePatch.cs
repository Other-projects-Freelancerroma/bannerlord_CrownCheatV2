using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class TradePatch
    {
        internal const string NoPenaltyKey =
            CheatKeys.GlobalNoTradePenalty;

        // ==========================================
        // РЕГИСТРАЦИЯ ЗАЩИТЫ ОТ ТОРГОВОГО ШТРАФА
        // ==========================================

        internal static void InstallNoPenalty(
            Harmony harmony)
        {
            MethodInfo target =
                RequireMethod(
                    typeof(DefaultTradeItemPriceFactorModel),
                    "GetTradePenalty",
                    typeof(ItemObject),
                    typeof(MobileParty),
                    typeof(PartyBase),
                    typeof(bool),
                    typeof(float),
                    typeof(float),
                    typeof(float));

            MethodInfo postfix =
                RequireMethod(
                    typeof(TradePatch),
                    nameof(TradePenaltyPostfix),
                    typeof(MobileParty),
                    typeof(float).MakeByRefType());

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // БЕЗ ТОРГОВОГО ШТРАФА
        // ==========================================

        private static void TradePenaltyPostfix(
            MobileParty __1,
            ref float __result)
        {
            if (!CheatSettings.Get(NoPenaltyKey))
                return;

            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                MobileParty.MainParty == null)
            {
                return;
            }

            // Только личный отряд игрока.

            if (__1 == null ||
                __1 != MobileParty.MainParty)
            {
                return;
            }

            // Убираем положительный штраф.
            //
            // Возможные отрицательные значения,
            // предоставляющие бонус, сохраняем.

            if (__result > 0f)
            {
                __result = 0f;
            }
        }
    }
}