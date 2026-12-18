using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class SkillPerkResetAction
    {
        internal static string ResetPerks(
            SkillObject skill)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                Hero.MainHero.HeroDeveloper == null ||
                skill == null)
            {
                return "Сброс умений недоступен.";
            }

            PerkHelper.ClearPerksForSkill(
                Hero.MainHero,
                skill);

            return $"Сброшены умения навыка: {skill.Name}.";
        }
    }
}