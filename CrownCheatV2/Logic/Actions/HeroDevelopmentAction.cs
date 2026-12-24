using System.Linq;

using CrownCheatV2.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;

namespace CrownCheatV2.Logic.Actions
{
    internal static class HeroDevelopmentAction
    {
        internal static bool CanDevelop(Hero hero)
        {
            if (Campaign.Current == null || hero == null ||
                !hero.IsAlive || hero.IsChild || hero.HeroDeveloper == null)
                return false;

            if (hero == Hero.MainHero)
                return true;

            return GameStateManager.Current?.ActiveState is MapState &&
                (ClanHeroAction.IsEligible(hero, true) ||
                 ClanHeroAction.IsEligible(hero, false));
        }

        internal static string SetSkillLevel(
            Hero hero, SkillObject skill, int level)
        {
            if (!CanDevelop(hero) || skill == null)
                return "Изменение навыка недоступно.";

            if (level < 0 || level > 330)
                return "Введите уровень от 0 до 330.";

            int current = hero.GetSkillValue(skill);

            if (level == current)
                return "Навык уже имеет такой уровень.";

            if (level < current && PerkObject.All.Any(p =>
                p != null && p.Skill == skill &&
                p.RequiredSkillValue > level && hero.GetPerkValue(p)))
            {
                return "Сначала сбросьте умения этого навыка.";
            }

            try
            {
                hero.HeroDeveloper.SetInitialSkillLevel(skill, level);
                return $"{hero.Name}: {skill.Name} — {hero.GetSkillValue(skill)}.";
            }
            catch (System.Exception ex)
            {
                CheatLogger.Error("Ошибка изменения навыка.", ex);
                return "Не удалось изменить навык. Проверьте журнал мода.";
            }
        }
    }
}