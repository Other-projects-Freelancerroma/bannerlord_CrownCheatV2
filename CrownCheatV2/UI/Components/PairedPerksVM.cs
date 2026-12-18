using CrownCheatV2.Logic.Actions;

using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PairedPerksVM : SkillActionVM
    {
        public PairedPerksVM()
            : base("Парные умения", true)
        {
        }

        [DataSourceProperty]
        public override string SkillActionButtonText
            => "Изучить";

        public override void ExecuteSkillAction()
        {
            bool allSkills = IsAllSkillsSelected;

            SkillObject skill = SelectedSkill;

            if (!allSkills && skill == null)
                return;

            string result =
                PairedPerksAction.LearnPairedPerks(
                    skill,
                    allSkills);

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}