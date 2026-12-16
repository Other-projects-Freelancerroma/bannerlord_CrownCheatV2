using System;
using System.Globalization;
using CrownCheatV2.Settings;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public class SliderVM : ItemVM
    {
        private readonly string _settingKey;
        private readonly string _description;

        private readonly int _minValue;
        private readonly int _maxValue;

        private int _value;

        public SliderVM(
            string name,
            string description,
            string settingKey,
            int minValue,
            int maxValue)
        {
            if (string.IsNullOrWhiteSpace(settingKey))
            {
                throw new ArgumentException(
                    "Ключ настройки не может быть пустым.",
                    nameof(settingKey));
            }

            if (maxValue <= minValue)
            {
                throw new ArgumentException(
                    "Максимальное значение должно быть больше минимального.");
            }

            _name = name;
            _description = description;
            _settingKey = settingKey;

            _minValue = minValue;
            _maxValue = maxValue;

            _value = Clamp(
                CheatSettings.GetInt(
                    _settingKey,
                    _minValue));
        }

        [DataSourceProperty]
        public override bool IsOption => true;

        [DataSourceProperty]
        public override bool IsSlider => true;

        [DataSourceProperty]
        public float Min => _minValue;

        [DataSourceProperty]
        public float Max => _maxValue;

        [DataSourceProperty]
        public bool IsDiscrete => true;

        [DataSourceProperty]
        public string Description => _description;

        [DataSourceProperty]
        public float Value
        {
            get => _value;

            set
            {
                if (float.IsNaN(value) ||
                    float.IsInfinity(value))
                {
                    return;
                }

                float clamped = Math.Max(
                    _minValue,
                    Math.Min(_maxValue, value));

                SetValue(
                    (int)Math.Round(
                        clamped,
                        MidpointRounding.AwayFromZero));
            }
        }

        [DataSourceProperty]
        public string InputText
        {
            get
            {
                return _value.ToString(
                    CultureInfo.InvariantCulture);
            }

            set
            {
                if (int.TryParse(
                    value,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int parsed))
                {
                    SetValue(parsed);
                }

                if (value != InputText)
                {
                    OnPropertyChanged(
                        nameof(InputText));
                }
            }
        }

        private int Clamp(int value)
        {
            return Math.Max(
                _minValue,
                Math.Min(_maxValue, value));
        }

        private void SetValue(int value)
        {
            int clamped = Clamp(value);

            if (_value == clamped)
                return;

            _value = clamped;

            CheatSettings.SetInt(
                _settingKey,
                _value);

            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(InputText));
        }

        public override void ExecuteBeginHint()
        {
            if (!string.IsNullOrEmpty(_description))
            {
                InformationManager.ShowTooltip(
                    typeof(string),
                    _description);
            }
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}