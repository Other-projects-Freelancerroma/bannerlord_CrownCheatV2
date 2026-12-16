using System;
using CrownCheatV2.Settings;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public class OptionVM : ItemVM
    {
        private readonly string _settingKey;
        private string _description;

        public OptionVM(
            string name,
            string description,
            string settingKey)
        {
            if (string.IsNullOrWhiteSpace(settingKey))
            {
                throw new ArgumentException(
                    "Ключ настройки не может быть пустым.",
                    nameof(settingKey));
            }

            _name = name;
            _description = description;
            _settingKey = settingKey;
        }

        [DataSourceProperty]
        public string Description
        {
            get => _description;
            set
            {
                if (_description != value)
                {
                    _description = value;

                    OnPropertyChanged(
                        nameof(Description));
                }
            }
        }

        [DataSourceProperty]
        public bool IsOn
        {
            get
            {
                return CheatSettings.Get(_settingKey);
            }

            set
            {
                if (CheatSettings.Get(_settingKey) != value)
                {
                    CheatSettings.Set(_settingKey, value);

                    OnPropertyChanged(nameof(IsOn));
                }
            }
        }

        [DataSourceProperty]
        public override bool IsOption => true;

        [DataSourceProperty]
        public override bool IsToggle => true;

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                _description);
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}