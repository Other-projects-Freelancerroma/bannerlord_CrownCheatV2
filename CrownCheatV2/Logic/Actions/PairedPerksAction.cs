using System.Collections.Generic;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class PairedPerksAction
    {
        internal static string LearnPairedPerks(
            SkillObject selectedSkill,
            bool allSkills)
        {
            return LearnPairedPerks(Hero.MainHero, selectedSkill, allSkills);
        }

        internal static string LearnPairedPerks(
            Hero hero, SkillObject selectedSkill, bool allSkills)
        {
            if (!HeroDevelopmentAction.CanDevelop(hero))
            {
                return "Изучение умений недоступно.";
            }

            if (!allSkills && selectedSkill == null)
            {
                return "Выберите навык.";
            }

            var developer = hero.HeroDeveloper;

            List<PerkObject> perksToLearn =
                new List<PerkObject>();

            HashSet<PerkObject> uniquePerks =
                new HashSet<PerkObject>();

            // Сначала формируем список доступных
            // альтернативных перков.

            foreach (PerkObject perk in PerkObject.All)
            {
                if (perk == null ||
                    perk.Skill == null)
                {
                    continue;
                }

                if (!allSkills &&
                    perk.Skill != selectedSkill)
                {
                    continue;
                }

                PerkObject alternative =
                    perk.AlternativePerk;

                if (alternative == null ||
                    alternative == perk ||
                    alternative.Skill != perk.Skill)
                {
                    continue;
                }

                // Первый перк уже должен быть изучен.

                if (!hero.GetPerkValue(perk))
                    continue;

                // Не изучаем перк, который уже открыт.

                if (hero.GetPerkValue(alternative))
                    continue;

                // Сохраняем требования к уровню навыка.

                int skillLevel =
                    hero.GetSkillValue(perk.Skill);

                if (skillLevel < perk.RequiredSkillValue ||
                    skillLevel <
                    alternative.RequiredSkillValue)
                {
                    continue;
                }

                if (uniquePerks.Add(alternative))
                {
                    perksToLearn.Add(alternative);
                }
            }

            // Изучаем собранные перки через
            // штатную механику игры.

            int learnedCount = 0;

            foreach (PerkObject perk in perksToLearn)
            {
                if (hero.GetPerkValue(perk))
                    continue;

                developer.AddPerk(perk);

                if (hero.GetPerkValue(perk))
                {
                    learnedCount++;
                }
            }

            if (learnedCount == 0)
            {
                return "Нет доступных парных умений.";
            }

            string targetName = allSkills
                ? "Все навыки"
                : selectedSkill.Name.ToString();

            return
                $"{targetName}: изучено парных умений — " +
                $"{learnedCount}.";
        }
    }
}