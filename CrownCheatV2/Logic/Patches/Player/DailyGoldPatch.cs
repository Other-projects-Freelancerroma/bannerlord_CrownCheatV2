using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.Player
{
    internal static class DailyGoldPatch
    {
        private static readonly TextObject Description =
            new TextObject("{=!}Другие доходы");

        internal static void Install(Harmony harmony)
        {
            // War Sails вызывает базовую модель для обоих расчётов,
            // поэтому отдельно NavalDLCClanFinanceModel не патчим.
            Type model = typeof(DefaultClanFinanceModel);
            Type[] signature =
            {
                typeof(Clan), typeof(bool), typeof(bool), typeof(bool)
            };

            MethodInfo change = AccessTools.DeclaredMethod(
                model, "CalculateClanGoldChange", signature);
            MethodInfo income = AccessTools.DeclaredMethod(
                model, "CalculateClanIncome", signature);
            MethodInfo postfix = AccessTools.DeclaredMethod(
                typeof(DailyGoldPatch), nameof(Postfix));

            if (change == null || income == null || postfix == null ||
                change.ReturnType != typeof(ExplainedNumber) ||
                income.ReturnType != typeof(ExplainedNumber))
            {
                throw new MissingMethodException(
                    model.FullName, "CalculateClanGoldChange / CalculateClanIncome");
            }

            harmony.Patch(change, postfix: new HarmonyMethod(postfix));
            harmony.Patch(income, postfix: new HarmonyMethod(postfix));
        }

        private static void Postfix(Clan __0, ref ExplainedNumber __result)
        {
            if (Campaign.Current == null ||
                !CheatSettings.Get(CheatKeys.CatalogDailyGoldEnabled))
                return;

            Hero hero = Hero.MainHero;
            if (hero == null || !hero.IsAlive ||
                __0 == null || __0 != Clan.PlayerClan || __0.Leader != hero)
                return;

            int amount = CheatSettings.GetInt(
                CheatKeys.CatalogDailyGoldAmount, 1000);

            // Ограничиваем бонус доступным местом в кошельке.
            long room = (long)int.MaxValue - hero.Gold;
            int bonus = (int)Math.Min(Math.Max(0L, room), Math.Max(0, amount));
            if (bonus > 0)
                __result.Add(bonus, Description);
        }
    }
}
