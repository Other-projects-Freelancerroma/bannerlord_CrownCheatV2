using System.Collections.Generic;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public abstract class DropdownVM : ItemVM
    {
        private int _dropdownSelectedIndex;

        protected DropdownVM(
            string name,
            IEnumerable<string> options)
        {
            _name = name;

            DropdownOptions =
                new MBBindingList<DropdownOptionVM>();

            if (options != null)
            {
                foreach (string option in options)
                {
                    DropdownOptions.Add(
                        new DropdownOptionVM(option));
                }
            }

            _dropdownSelectedIndex =
                DropdownOptions.Count > 0 ? 0 : -1;
        }

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM>
            DropdownOptions
        { get; }

        [DataSourceProperty]
        public virtual int DropdownSelectedIndex
        {
            get
            {
                return _dropdownSelectedIndex;
            }

            set
            {
                if (value < 0 ||
                    value >= DropdownOptions.Count)
                {
                    return;
                }

                if (_dropdownSelectedIndex == value)
                    return;

                _dropdownSelectedIndex = value;

                OnPropertyChanged(
                    nameof(DropdownSelectedIndex));

                OnPropertyChanged(
                    nameof(DropdownSelectedName));
            }
        }

        [DataSourceProperty]
        public string DropdownSelectedName
        {
            get
            {
                int index = DropdownSelectedIndex;

                if (index < 0 ||
                    index >= DropdownOptions.Count)
                {
                    return "Нет вариантов";
                }

                return DropdownOptions[index].Name;
            }
        }
    }

    public sealed class DropdownOptionVM : ViewModel
    {
        public DropdownOptionVM(string name)
        {
            Name = name ?? string.Empty;
        }

        [DataSourceProperty]
        public string Name { get; }
    }
}