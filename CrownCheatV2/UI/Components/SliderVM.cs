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

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

        public SliderVM(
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

            // Получаем описание настройки
            // из единого реестра читов.

            if (!CheatRegistry.TryGet(
                    settingKey,
                    out CheatDefinition definition))
            {
                throw new ArgumentException(
                    "Неизвестная настройка: " +
                    settingKey,
                    nameof(settingKey));
            }

            if (!definition.IsSlider)
            {
                throw new ArgumentException(
                    "Настройка не является ползунком: " +
                    settingKey,
                    nameof(settingKey));
            }

            if (definition.MaxValue <=
                definition.MinValue)
            {
                throw new InvalidOperationException(
                    "Некорректный диапазон ползунка: " +
                    settingKey);
            }

            _name = name;

            _description = description;

            _settingKey = definition.Key;

            // Диапазон определяется исключительно
            // описанием настройки в реестре.

            _minValue = definition.MinValue;

            _maxValue = definition.MaxValue;

            _value = Clamp(
                CheatSettings.GetInt(
                    _settingKey,
                    definition.DefaultValue));
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsOption => true;

        [DataSourceProperty]
        public override bool IsSlider => true;

        // ==========================================
        // ДИАПАЗОН ПОЛЗУНКА
        // ==========================================

        [DataSourceProperty]
        public float Min => _minValue;

        [DataSourceProperty]
        public float Max => _maxValue;

        [DataSourceProperty]
        public bool IsDiscrete => true;

        // ==========================================
        // ОПИСАНИЕ
        // ==========================================

        [DataSourceProperty]
        public string Description =>
            _description;

        // ==========================================
        // ЗНАЧЕНИЕ ПОЛЗУНКА
        // ==========================================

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
                    Math.Min(
                        _maxValue,
                        value));

                SetValue(
                    (int)Math.Round(
                        clamped,
                        MidpointRounding.AwayFromZero));
            }
        }

        // ==========================================
        // ТЕКСТОВОЕ ЗНАЧЕНИЕ
        // ==========================================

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

        // ==========================================
        // ОГРАНИЧЕНИЕ ЗНАЧЕНИЯ
        // ==========================================

        private int Clamp(
            int value)
        {
            return Math.Max(
                _minValue,
                Math.Min(
                    _maxValue,
                    value));
        }

        // ==========================================
        // ИЗМЕНЕНИЕ ЗНАЧЕНИЯ
        // ==========================================

        private void SetValue(
            int value)
        {
            int clamped =
                Clamp(value);

            if (_value == clamped)
                return;

            _value = clamped;

            CheatSettings.SetInt(
                _settingKey,
                _value);

            OnPropertyChanged(
                nameof(Value));

            OnPropertyChanged(
                nameof(InputText));
        }

        // ==========================================
        // ПОДСКАЗКА
        // ==========================================

        public override void ExecuteBeginHint()
        {
            if (!string.IsNullOrEmpty(
                    _description))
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