using System;

using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public class OptionVM : ItemVM
    {
        private readonly string _settingKey;
        private readonly string _description;

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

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

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsToggle => true;

        // ==========================================
        // СОСТОЯНИЕ ГАЛОЧКИ
        // ==========================================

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
                    CheatSettings.Set(
                        _settingKey,
                        value);

                    OnPropertyChanged(
                        nameof(IsOn));
                }
            }
        }

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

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