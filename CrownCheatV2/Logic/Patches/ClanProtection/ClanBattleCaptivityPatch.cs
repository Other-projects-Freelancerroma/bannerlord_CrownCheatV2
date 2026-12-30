using System;
using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Logic.Patches.ClanProtection
{
    internal static class ClanBattleCaptivityPatch
    {
        internal const string SettingKey =
            CheatKeys.ClanNoBattleCaptivity;

        // ==========================================
        // РЕГИСТРАЦИЯ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo original = RequireMethod(
                typeof(Hero),
                "CanBecomePrisoner");

            if (original.IsStatic ||
                original.ReturnType != typeof(bool))
            {
                throw new InvalidOperationException(
                    "Hero.CanBecomePrisoner signature mismatch.");
            }

            harmony.Patch(
                original,
                postfix: CreatePatch(
                    typeof(ClanBattleCaptivityPatch),
                    nameof(CanBecomePrisonerPostfix)));
        }

        // ==========================================
        // ШТАТНОЕ ИЗБЕЖАНИЕ ПЛЕНЕНИЯ
        // ==========================================

        private static void CanBecomePrisonerPostfix(
            Hero __instance,
            ref bool __result)
        {
            // Сохраняем ванильный отказ в пленении.
            // Не меняем результат при выключенном чите.

            if (!__result ||
                Campaign.Current == null ||
                !CheatSettings.Get(SettingKey))
            {
                return;
            }

            Hero mainHero = Hero.MainHero;
            Clan playerClan = Clan.PlayerClan;

            if (mainHero == null ||
                playerClan == null ||
                __instance == null ||
                __instance == mainHero ||
                !__instance.IsAlive ||
                __instance.IsPrisoner)
            {
                return;
            }

            // Hero.Clan учитывает и CompanionOf:
            // нанятые спутники относятся к клану ГГ.

            if (__instance.Clan != playerClan)
                return;

            // В MapEvent.CaptureDefeatedPartyMembers
            // false ведёт к штатной ветке, в которой
            // игра сама делает героя беглецом.
            // Не изменяем ростеры, здоровье, состояние
            // героя и события пленения напрямую.

            __result = false;
        }
    }
}
