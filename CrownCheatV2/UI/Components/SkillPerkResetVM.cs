using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillPerkResetVM : SkillActionVM
    {
        private readonly Func<Hero> _getHero;

        public SkillPerkResetVM()
            : this(() => Hero.MainHero)
        {
        }

        internal SkillPerkResetVM(Func<Hero> getHero)
            : base("Сброс умений", true)
        {
            _getHero = getHero;
        }

        [DataSourceProperty]
        public override string SkillActionButtonText => "Сбросить";

        public override void ExecuteSkillAction()
        {
            Hero hero = _getHero();
            SkillObject skill = SelectedSkill;
            bool allSkills = IsAllSkillsSelected;

            if (!HeroDevelopmentAction.CanDevelop(hero))
                return;

            if (!allSkills)
            {
                if (skill != null)
                    Reset(hero, skill, false);

                return;
            }

            Campaign campaign = Campaign.Current;

            InformationManager.ShowInquiry(new InquiryData(
                "Сброс всех умений",
                $"Сбросить все изученные умения персонажа {hero.Name}?",
                true, true, "Сбросить", "Отмена",
                () =>
                {
                    if (Campaign.Current == campaign && _getHero() == hero)
                        Reset(hero, null, true);
                },
                null));
        }

        private static void Reset(
            Hero hero, SkillObject skill, bool allSkills)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    SkillPerkResetAction.ResetPerks(hero, skill, allSkills)));
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Ошибка сброса умений.", ex);
                InformationManager.DisplayMessage(new InformationMessage(
                    "Ошибка сброса умений. Проверьте журнал мода."));
            }
        }
    }
}