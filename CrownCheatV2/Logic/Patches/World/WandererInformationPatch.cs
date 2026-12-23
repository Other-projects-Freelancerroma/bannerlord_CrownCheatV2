using System.Reflection;

using HarmonyLib;

using CrownCheatV2.Settings;

using static CrownCheatV2.Core.HarmonyPatchHelper;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Patches.World
{
    internal static class WandererInformationPatch
    {
        // ==========================================
        // РЕГИСТРАЦИЯ ПАТЧЕЙ
        // ==========================================

        internal static void Install(Harmony harmony)
        {
            MethodInfo informationMethod =
                RequireMethod(
                    typeof(CampaignUIHelper),
                    "IsHeroInformationHidden",
                    typeof(Hero),
                    typeof(TextObject).MakeByRefType());

            MethodInfo visibilityMethod =
                RequireMethod(
                    typeof(DefaultEncyclopediaHeroPage),
                    "CanPlayerSeeValuesOf",
                    typeof(Hero));

            MethodInfo refreshMethod =
                RequireMethod(
                    typeof(EncyclopediaHeroPageVM),
                    "Refresh");

            harmony.Patch(
                informationMethod,
                postfix: CreatePatch(
                    typeof(WandererInformationPatch),
                    nameof(InformationPostfix)));

            harmony.Patch(
                visibilityMethod,
                postfix: CreatePatch(
                    typeof(WandererInformationPatch),
                    nameof(VisibilityPostfix)));

            harmony.Patch(
                refreshMethod,
                prefix: CreatePatch(
                    typeof(WandererInformationPatch),
                    nameof(RefreshPrefix)),
                postfix: CreatePatch(
                    typeof(WandererInformationPatch),
                    nameof(LocationPostfix)));
        }

        // ==========================================
        // РАСКРЫТИЕ ИНФОРМАЦИИ
        // ==========================================

        private static void InformationPostfix(
            Hero __0,
            ref TextObject __1,
            ref bool __result)
        {
            if (!ShouldReveal(__0))
                return;

            __result = false;

            __1 = TextObject.GetEmpty();
        }

        // ==========================================
        // СПИСОК ГЕРОЕВ В ЭНЦИКЛОПЕДИИ
        // ==========================================

        private static void VisibilityPostfix(
            Hero __0,
            ref bool __result)
        {
            if (!ShouldReveal(__0))
                return;

            __result = true;
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СТРАНИЦЫ
        // ==========================================

        private static void RefreshPrefix(
            EncyclopediaHeroPageVM __instance,
            Hero ____hero,
            ref TextObject ____infoHiddenReasonText)
        {
            if (Campaign.Current == null ||
                __instance == null ||
                ____hero == null ||
                ____hero.CharacterObject == null ||
                !____hero.IsWanderer)
            {
                return;
            }

            // Повторно проверяем доступность информации.
            //
            // При выключенном чите игровой метод
            // возвращает ванильный результат.

            __instance.IsInformationHidden =
                CampaignUIHelper.IsHeroInformationHidden(
                    ____hero,
                    out ____infoHiddenReasonText);
        }

        // ==========================================
        // МЕСТОПОЛОЖЕНИЕ СТРАННИКА
        // ==========================================

        private static void LocationPostfix(
            EncyclopediaHeroPageVM __instance,
            Hero ____hero)
        {
            if (!ShouldReveal(____hero))
                return;

            if (__instance == null)
                return;

            // Для известных героев используем
            // стандартную игровую информацию.

            if (____hero.IsKnownToPlayer)
                return;

            // Не подменяем информацию о пленниках
            // и персонажах со специальным состоянием.

            if (____hero.IsPrisoner ||
                ____hero.IsFugitive ||
                ____hero.CurrentSettlement == null)
            {
                return;
            }

            // Местоположение отображается только
            // в интерфейсе энциклопедии.
            //
            // Игровые данные не изменяются.

            __instance.LastSeenText =
                new TextObject("Находится в {SETTLEMENT}")
                    .SetTextVariable(
                        "SETTLEMENT",
                        ____hero.CurrentSettlement
                            .EncyclopediaLinkWithName)
                    .ToString();
        }

        // ==========================================
        // ОБЩИЕ УСЛОВИЯ
        // ==========================================

        private static bool ShouldReveal(Hero hero)
        {
            // Сначала проверяем состояние чита.
            //
            // При отключённом чите никаких
            // дополнительных проверок персонажа.

            if (!CheatSettings.Get(
                    CheatKeys.GlobalRevealWanderers))
            {
                return false;
            }

            return Campaign.Current != null &&
                   hero != null &&
                   hero.CharacterObject != null &&
                   hero.IsAlive &&
                   hero.IsWanderer;
        }
    }
}