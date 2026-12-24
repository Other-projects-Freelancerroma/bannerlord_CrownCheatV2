using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PairedPerksVM : SkillActionVM
    {
        private readonly Func<Hero> _getHero;

        public PairedPerksVM()
            : this(() => Hero.MainHero)
        {
        }

        internal PairedPerksVM(Func<Hero> getHero)
            : base("Парные умения", true)
        {
            _getHero = getHero;
        }

        [DataSourceProperty]
        public override string SkillActionButtonText => "Изучить";

        public override void ExecuteSkillAction()
        {
            bool allSkills = IsAllSkillsSelected;
            SkillObject skill = SelectedSkill;

            if (!allSkills && skill == null)
                return;

            try
            {
                string result = PairedPerksAction.LearnPairedPerks(
                    _getHero(), skill, allSkills);

                InformationManager.DisplayMessage(
                    new InformationMessage(result));
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Ошибка изучения парных умений.", ex);
                InformationManager.DisplayMessage(new InformationMessage(
                    "Ошибка изучения умений. Проверьте журнал мода."));
            }
        }
    }
}