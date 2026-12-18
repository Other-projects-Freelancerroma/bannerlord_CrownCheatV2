using CrownCheatV2.Logic.Actions;

using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillPerkResetVM : SkillActionVM
    {
        public SkillPerkResetVM()
            : base("Сброс умений")
        {
        }

        [DataSourceProperty]
        public float SkillDropdownHeight =>
            DropdownLayout.GetHeight(DropdownOptions.Count);

        [DataSourceProperty]
        public override bool IsPerkResetter => true;

        [DataSourceProperty]
        public override string SkillActionButtonText
            => "Сбросить";

        public override void ExecuteSkillAction()
        {
            SkillObject skill = SelectedSkill;

            if (skill == null)
                return;

            string result =
                SkillPerkResetAction.ResetPerks(skill);

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}