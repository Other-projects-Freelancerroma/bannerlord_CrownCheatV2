using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class SkillExperienceAction
    {
        private const int EngineSkillLimit = 1023;

        internal static int GetNaturalSkillLimit(
            Hero hero,
            SkillObject skill)
        {
            if (Campaign.Current == null ||
                hero == null ||
                skill == null ||
                hero.HeroDeveloper == null)
            {
                return 0;
            }

            var model =
                Campaign.Current.Models.CharacterDevelopmentModel;

            int focus = hero.HeroDeveloper.GetFocus(skill);

            int level = hero.GetSkillValue(skill);

            while (level < EngineSkillLimit)
            {
                float learningRate =
                    model.CalculateLearningRate(
                        hero.CharacterAttributes,
                        focus,
                        level,
                        skill,
                        false).ResultNumber;

                if (float.IsNaN(learningRate) ||
                    learningRate <= 0f)
                {
                    break;
                }

                level++;
            }

            return level;
        }

        internal static string AddExperience(
            SkillObject skill,
            int experience)
        {
            return AddExperience(
                Campaign.Current == null ? null : Hero.MainHero,
                skill,
                experience);
        }

        internal static string AddExperience(
            Hero hero,
            SkillObject skill,
            int experience)
        {
            if (Campaign.Current == null ||
                hero == null ||
                skill == null)
            {
                return "Навык недоступен.";
            }

            if (experience <= 0)
            {
                return "Введите положительное количество опыта.";
            }

            if (hero != Hero.MainHero &&
                !HeroDevelopmentAction.CanDevelop(hero))
            {
                return "Развитие персонажа недоступно.";
            }

            var developer = hero.HeroDeveloper;

            if (developer == null)
            {
                return "Развитие персонажа недоступно.";
            }

            var developmentModel =
                Campaign.Current.Models.CharacterDevelopmentModel;

            int currentLevel = hero.GetSkillValue(skill);

            int maximumLevel =
                GetNaturalSkillLimit(hero, skill);

            if (currentLevel >= maximumLevel)
            {
                return
                    $"{skill.Name}: достигнут предел обучения.";
            }

            float currentXp = developer.GetSkillXp(skill);

            float maximumXp =
                developmentModel.GetXpRequiredForSkillLevel(
                    maximumLevel);

            double availableXp =
                (double)maximumXp - currentXp;

            if (availableXp <= 0d)
            {
                return
                    $"{skill.Name}: достигнут предел обучения.";
            }

            double experienceToAdd =
                Math.Min(experience, availableXp);

            float multiplier =
                Campaign.Current.Models.GenericXpModel
                    .GetXpMultiplier(hero);

            if (multiplier <= 0f ||
                float.IsNaN(multiplier) ||
                float.IsInfinity(multiplier))
            {
                return "Начисление опыта недоступно.";
            }

            float rawExperience =
                (float)(experienceToAdd / multiplier);

            if (rawExperience <= 0f ||
                float.IsInfinity(rawExperience))
            {
                return "Некорректное количество опыта.";
            }

            // Защита от погрешности округления float.

            if (currentXp + rawExperience * multiplier >
                maximumXp)
            {
                rawExperience *= 0.999999f;
            }

            // Первый false:
            // не начисляем общий опыт персонажу
            // и не применяем коэффициент обучения.
            //
            // Второй false:
            // отключаем стандартное уведомление.

            developer.AddSkillXp(
                skill,
                rawExperience,
                false,
                false);

            float addedXp =
                developer.GetSkillXp(skill) - currentXp;

            int newLevel = hero.GetSkillValue(skill);

            return
                $"{skill.Name}: +{addedXp:0.##} опыта. " +
                $"Уровень: {newLevel}/{maximumLevel}.";
        }
    }
}