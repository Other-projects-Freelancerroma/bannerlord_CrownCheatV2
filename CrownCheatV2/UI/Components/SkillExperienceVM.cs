using CrownCheatV2.Logic.Actions;

using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillExperienceVM : SkillActionVM
    {
        public SkillExperienceVM()
            : base("Опыт навыка")
        {
        }

        [DataSourceProperty]
        public float SkillDropdownHeight =>
            DropdownLayout.GetHeight(DropdownOptions.Count);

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

            string result =
                SkillExperienceAction.AddExperience(
                    skill,
                    experience);

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}