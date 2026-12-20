using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Settlements;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyHideoutPatch
    {
        public const string SettingKey =
            CheatKeys.PartyGuaranteedHideoutClear;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo original = AccessTools.DeclaredMethod(
                typeof(DefaultHideoutModel),
                nameof(DefaultHideoutModel
                    .GetSendTroopsSuccessChance),
                new Type[]
                {
                    typeof(Hideout)
                });

            if (original == null ||
                original.ReturnType != typeof(float))
            {
                throw new MissingMethodException(
                    typeof(DefaultHideoutModel).FullName,
                    "GetSendTroopsSuccessChance");
            }

            MethodInfo postfix = AccessTools.DeclaredMethod(
                typeof(PartyHideoutPatch),
                nameof(SuccessChancePostfix));

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(PartyHideoutPatch).FullName,
                    nameof(SuccessChancePostfix));
            }

            harmony.Patch(
                original,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // ГАРАНТИРОВАННАЯ ЗАЧИСТКА УКРЫТИЯ
        // ==========================================

        private static void SuccessChancePostfix(
            Hideout hideout,
            ref float __result)
        {
            if (!CheatSettings.Get(SettingKey))
                return;

            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                hideout == null)
            {
                return;
            }

            // 1.0 соответствует вероятности 100%.
            //
            // Эта модель рассчитывает вероятность
            // зачистки укрытия воинами главного героя.
            //
            // Остальные игровые механики не изменяем.

            __result = 1f;
        }
    }
}