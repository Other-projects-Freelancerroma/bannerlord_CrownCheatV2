using System;
using System.Reflection;
using HarmonyLib;
using CrownCheatV2.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Patches.Party
{
    internal static class PartyRecruitmentPatch
    {
        internal const string SettingKey =
            CheatKeys.PartyAllRecruitSlots;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo original = AccessTools.DeclaredMethod(
                typeof(HeroHelper),
                "HeroCanRecruitFromHero",
                new[]
                {
                    typeof(Hero),
                    typeof(Hero),
                    typeof(int)
                });

            if (original == null ||
                original.ReturnType != typeof(bool))
            {
                throw new MissingMethodException(
                    typeof(HeroHelper).FullName,
                    "HeroCanRecruitFromHero");
            }

            MethodInfo postfix = AccessTools.DeclaredMethod(
                typeof(PartyRecruitmentPatch),
                nameof(CanRecruitPostfix));

            if (postfix == null)
            {
                throw new MissingMethodException(
                    typeof(PartyRecruitmentPatch).FullName,
                    nameof(CanRecruitPostfix));
            }

            harmony.Patch(
                original,
                postfix: new HarmonyMethod(postfix));
        }

        // ==========================================
        // ПРОВЕРКА СОСТОЯНИЯ ЧИТА
        // ==========================================

        private static bool IsEnabled()
        {
            return Campaign.Current != null &&
                   Hero.MainHero != null &&
                   CheatSettings.Get(SettingKey);
        }

        // ==========================================
        // ДОСТУПНОСТЬ ЯЧЕЕК НАЙМА
        // ==========================================

        private static void CanRecruitPostfix(
            Hero __0,
            Hero __1,
            int __2,
            ref bool __result)
        {
            // Если ячейка уже доступна,
            // оставляем ванильный результат.

            if (__result)
                return;

            if (!IsEnabled())
                return;

            Hero buyerHero = __0;
            Hero sellerHero = __1;
            int index = __2;

            // Чит действует исключительно
            // для главного героя.

            if (buyerHero != Hero.MainHero)
                return;

            if (sellerHero == null ||
                sellerHero.VolunteerTypes == null)
            {
                return;
            }

            // Проверяем существование ячейки.

            if (index < 0 ||
                index >= sellerHero.VolunteerTypes.Length)
            {
                return;
            }

            // Разрешаем доступ к ячейке независимо
            // от отношений и требований навыков.

            __result = true;
        }
    }
}