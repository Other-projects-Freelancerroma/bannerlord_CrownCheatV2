using System;

using CrownCheatV2.Settings;

using HarmonyLib;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

using static CrownCheatV2.Core.HarmonyPatchHelper;

namespace CrownCheatV2.Logic.Patches.Player
{
    internal static class SkillExperienceMultiplierPatch
    {
        // ==========================================
        // РЕГИСТРАЦИЯ HARMONY
        // ==========================================

        internal static void Install(
            Harmony harmony)
        {
            harmony.Patch(
                RequireMethod(
                    typeof(HeroDeveloper),
                    "AddSkillXp",
                    typeof(SkillObject),
                    typeof(float),
                    typeof(bool),
                    typeof(bool)),
                prefix: CreatePatch(
                    typeof(SkillExperienceMultiplierPatch),
                    nameof(AddSkillXpPrefix)));
        }

        // ==========================================
        // УСКОРЕННОЕ ОБУЧЕНИЕ НАВЫКАМ
        // ==========================================

        private static void AddSkillXpPrefix(
            HeroDeveloper __instance,
            SkillObject skill,
            ref float rawXp,
            bool isAffectedByFocusFactor)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                __instance == null ||
                skill == null)
            {
                return;
            }

            // Только главный герой.

            if (!ReferenceEquals(
                    __instance,
                    Hero.MainHero.HeroDeveloper))
            {
                return;
            }

            // Работаем только с обычным обучением.
            //
            // Ручное добавление опыта навыка
            // использует false и не должно
            // дополнительно умножаться.

            if (!isAffectedByFocusFactor)
                return;

            if (rawXp <= 0f ||
                float.IsNaN(rawXp) ||
                float.IsInfinity(rawXp))
            {
                return;
            }

            // Получаем индивидуальную настройку
            // конкретного навыка.

            if (!SkillLearningSettings.TryGet(
                    skill.StringId,
                    out SkillLearningSettings.Entry entry))
            {
                return;
            }

            int multiplier =
                CheatSettings.GetInt(
                    entry.Key,
                    1);

            if (multiplier <= 1)
                return;

            // Увеличиваем исходный опыт до
            // применения штатных коэффициентов
            // обучения и начисления общего опыта.

            double multipliedXp =
                (double)rawXp * multiplier;

            if (double.IsNaN(multipliedXp) ||
                double.IsInfinity(multipliedXp) ||
                multipliedXp >= int.MaxValue)
            {
                return;
            }

            rawXp = (float)multipliedXp;
        }
    }
}