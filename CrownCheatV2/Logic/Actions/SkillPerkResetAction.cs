using System.Linq;

using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class SkillPerkResetAction
    {
        internal static string ResetPerks(SkillObject skill)
        {
            return ResetPerks(Hero.MainHero, skill, false);
        }

        internal static string ResetPerks(
            Hero hero, SkillObject skill, bool allSkills)
        {
            if (!HeroDevelopmentAction.CanDevelop(hero) ||
                (!allSkills && skill == null))
                return "Сброс умений недоступен.";

            if (!allSkills)
            {
                PerkHelper.ClearPerksForSkill(hero, skill);
                return $"{hero.Name}: сброшены умения навыка {skill.Name}.";
            }

            var skills = PerkObject.All
                .Where(p => p != null && p.Skill != null &&
                    hero.GetPerkValue(p))
                .Select(p => p.Skill)
                .Distinct()
                .ToList();

            foreach (SkillObject item in skills)
                PerkHelper.ClearPerksForSkill(hero, item);

            return $"{hero.Name}: сброшены умения всех навыков.";
        }
    }
}