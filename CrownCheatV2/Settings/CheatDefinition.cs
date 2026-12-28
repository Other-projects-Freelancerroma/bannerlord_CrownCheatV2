using System;
using System.Globalization;
using CrownCheatV2.UI.ViewModels;

namespace CrownCheatV2.Settings
{
    internal sealed class CheatDefinition
    {
        public string Key { get; }

        public string Name { get; }

        public CheatTabId Tab { get; }

        public bool IsSlider { get; }

        public int MinValue { get; }

        public int MaxValue { get; }

        public int DefaultValue { get; }

        public int InactiveMaxValue { get; }

        // Параметр другого чита, а не самостоятельный активный чит.
        public bool IsParameterOnly { get; }

        private readonly Func<bool> _availability;

        public bool IsAvailable =>
            _availability == null ||
            _availability();

        // ==========================================
        // ГАЛОЧКА
        // ==========================================

        internal CheatDefinition(
            string key,
            string name,
            CheatTabId tab,
            Func<bool> availability)
        {
            Key = key;
            Name = name;
            Tab = tab;

            IsSlider = false;

            MinValue = 0;
            MaxValue = 1;
            DefaultValue = 0;
            InactiveMaxValue = 0;

            _availability = availability;
        }

        // ==========================================
        // ПОЛЗУНОК
        // ==========================================

        internal CheatDefinition(
            string key,
            string name,
            CheatTabId tab,
            int minValue,
            int maxValue,
            int defaultValue,
            int inactiveMaxValue,
            Func<bool> availability,
            bool isParameterOnly = false)
        {
            Key = key;
            Name = name;
            Tab = tab;

            IsSlider = true;

            MinValue = minValue;
            MaxValue = maxValue;
            DefaultValue = defaultValue;
            InactiveMaxValue = inactiveMaxValue;
            IsParameterOnly = isParameterOnly;

            _availability = availability;
        }

        // ==========================================
        // ВАНИЛЬНОЕ ЗНАЧЕНИЕ
        // ==========================================

        public string GetDefaultValue()
        {
            if (!IsSlider)
                return "false";

            return DefaultValue.ToString(
                CultureInfo.InvariantCulture);
        }

        // ==========================================
        // ПРОВЕРКА И НОРМАЛИЗАЦИЯ ЗНАЧЕНИЯ
        // ==========================================

        public string Normalize(string value)
        {
            if (!IsSlider)
            {
                if (bool.TryParse(
                        value,
                        out bool enabled))
                {
                    return enabled
                        ? "true"
                        : "false";
                }

                return GetDefaultValue();
            }

            if (!int.TryParse(
                    value,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int number))
            {
                return GetDefaultValue();
            }

            number = Math.Max(
                MinValue,
                Math.Min(
                    MaxValue,
                    number));

            return number.ToString(
                CultureInfo.InvariantCulture);
        }

        // ==========================================
        // ПРОВЕРКА АКТИВНОСТИ ЧИТА
        // ==========================================

        public bool IsActive()
        {
            if (IsParameterOnly)
                return false;

            if (!IsSlider)
            {
                return CheatSettings.Get(Key);
            }

            int value = CheatSettings.GetInt(
                Key,
                DefaultValue);

            return value > InactiveMaxValue;
        }
    }
}