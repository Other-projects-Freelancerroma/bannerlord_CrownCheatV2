using System.Collections.Generic;
using System.Linq;

using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public abstract class SkillActionVM : DropdownVM
    {
        private readonly List<SkillObject> _skills;

        private readonly bool _includeAllSkills;

        private string _inputText = "1000";

        protected SkillActionVM(
            string name,
            bool includeAllSkills = false)
            : this(
                name,
                GetAvailableSkills(),
                includeAllSkills)
        {
        }

        private SkillActionVM(
            string name,
            List<SkillObject> skills,
            bool includeAllSkills)
            : base(
                name,
                GetOptionNames(
                    skills,
                    includeAllSkills))
        {
            _skills = skills;

            _includeAllSkills = includeAllSkills;
        }

        [DataSourceProperty]
        public override bool IsSkillAction => true;

        // ==========================================
        // ДИНАМИЧЕСКАЯ ВЫСОТА СПИСКА
        // ==========================================

        [DataSourceProperty]
        public float SkillDropdownHeight =>
            DropdownLayout.GetHeight(
                DropdownOptions.Count);

        // ==========================================
        // ПОЛЕ ВВОДА
        // ==========================================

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

        [DataSourceProperty]
        public abstract string SkillActionButtonText
        {
            get;
        }

        // ==========================================
        // ВЫБРАННЫЙ НАВЫК
        // ==========================================

        protected bool IsAllSkillsSelected
        {
            get
            {
                return _includeAllSkills &&
                       DropdownSelectedIndex == 0;
            }
        }

        protected SkillObject SelectedSkill
        {
            get
            {
                int index = DropdownSelectedIndex;

                // Первый вариант — "Все навыки".
                // Он не является игровым навыком.

                if (_includeAllSkills)
                {
                    index--;
                }

                if (index < 0 ||
                    index >= _skills.Count)
                {
                    return null;
                }

                return _skills[index];
            }
        }

        // ==========================================
        // ФОРМИРОВАНИЕ СПИСКА
        // ==========================================

        private static IEnumerable<string>
            GetOptionNames(
                List<SkillObject> skills,
                bool includeAllSkills)
        {
            if (includeAllSkills)
            {
                yield return "Все навыки";
            }

            foreach (SkillObject skill in skills)
            {
                yield return skill.Name.ToString();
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

        public abstract void ExecuteSkillAction();
    }
}