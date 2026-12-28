using System;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillExperienceVM : SkillActionVM
    {
        private readonly Func<Hero> _getHero;
        private readonly Action _refresh;

        public SkillExperienceVM()
            : base("Опыт навыка")
        {
        }

        internal SkillExperienceVM(
            Func<Hero> getHero,
            Action refresh)
            : this()
        {
            _getHero = getHero ??
                throw new ArgumentNullException(nameof(getHero));

            _refresh = refresh;
        }

        [DataSourceProperty]
        public override bool IsSkillAdder => true;

        [DataSourceProperty]
        public override string SkillActionButtonText
            => "Добавить";

        public override void ExecuteSkillAction()
        {
            SkillObject skill = SelectedSkill;

            if (skill == null)
                return;

            if (!int.TryParse(
                    InputText,
                    out int experience) ||
                experience <= 0)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите положительное количество опыта."));

                return;
            }

            string result;

            if (_getHero == null)
            {
                result = SkillExperienceAction.AddExperience(
                    skill,
                    experience);
            }
            else
            {
                Hero hero = _getHero();

                if (!HeroDevelopmentAction.CanDevelop(hero))
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage(
                            "Развитие персонажа недоступно."));

                    return;
                }

                result = SkillExperienceAction.AddExperience(
                    hero,
                    skill,
                    experience);

                _refresh?.Invoke();
            }

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}