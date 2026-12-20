using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.Kingdom
{
    internal static class DailyInfluencePatch
    {
        internal const string SettingKey =
            CheatKeys.KingdomDailyInfluence;

        private static readonly TextObject BonusDescription =
            new TextObject("{=!}CrownCheat: ежедневный бонус");

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            MethodInfo target =
                AccessTools.DeclaredMethod(
                    typeof(DefaultClanPoliticsModel),
                    "CalculateInfluenceChange",
                    new[]
                    {
                        typeof(Clan),
                        typeof(bool)
                    });

            if (target == null ||
                target.ReturnType !=
                    typeof(ExplainedNumber))
            {
                throw new MissingMethodException(
                    "DefaultClanPoliticsModel.CalculateInfluenceChange");
            }

            MethodInfo postfix =
                AccessTools.DeclaredMethod(
                    typeof(DailyInfluencePatch),
                    nameof(Postfix));

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(DailyInfluencePatch).FullName,
                    nameof(Postfix));
            }

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // ЕЖЕДНЕВНЫЙ ПРИРОСТ ВЛИЯНИЯ
        // ==========================================

        private static void Postfix(
            Clan __0,
            ref ExplainedNumber __result)
        {
            if (Campaign.Current == null)
                return;

            Clan playerClan =
                Clan.PlayerClan;

            if (playerClan == null ||
                __0 != playerClan)
            {
                return;
            }

            // Получаем уже проверенное
            // значение из настроек.

            int bonus =
                CheatSettings.GetInt(SettingKey);

            if (bonus <= 0)
                return;

            __result.Add(
                bonus,
                BonusDescription);
        }
    }
}