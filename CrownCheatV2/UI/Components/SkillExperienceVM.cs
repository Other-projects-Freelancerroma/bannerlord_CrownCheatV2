using System.Collections.Generic;
using System.Linq;
using CrownCheatV2.Logic.Actions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class SkillExperienceVM : DropdownVM
    {
        private readonly List<SkillObject> _skills;

        private string _inputText = "1000";

        public SkillExperienceVM()
            : this(GetAvailableSkills())
        {
        }

        private SkillExperienceVM(
            List<SkillObject> skills)
            : base(
                "Опыт навыка",
                skills.Select(
                    skill => skill.Name.ToString()))
        {
            _skills = skills;
        }

        [DataSourceProperty]
        public override bool IsSkillAdder => true;

        [DataSourceProperty]
        public string InputText
        {
            get
            {
                return _inputText;
            }

            set
            {
                if (_inputText == value)
                    return;

                _inputText = value;

                OnPropertyChanged(nameof(InputText));
            }
        }

        private static List<SkillObject>
            GetAvailableSkills()
        {
            if (Game.Current == null)
            {
                return new List<SkillObject>();
            }

            return Game.Current.ObjectManager
                .GetObjectTypeList<SkillObject>()
                .Where(skill =>
                    skill != null &&
                    skill.Name != null)
                .ToList();
        }

        public void ExecuteAddXp()
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null)
            {
                return;
            }

            int index = DropdownSelectedIndex;

            if (index < 0 || index >= _skills.Count)
            {
                return;
            }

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

            SkillObject selectedSkill = _skills[index];

            string result =
                SkillExperienceAction.AddExperience(
                    selectedSkill,
                    experience);

            InformationManager.DisplayMessage(
                new InformationMessage(result));
        }
    }
}