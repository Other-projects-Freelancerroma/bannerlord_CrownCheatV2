using System;
using System.Globalization;

using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class DailyInfluenceVM : ItemVM
    {
        private const string SettingKey = CheatKeys.KingdomDailyInfluence;

        private readonly int _minAmount;
        private readonly int _maxAmount;
        private string _inputText;

        public DailyInfluenceVM(string name)
        {
            _name = name;

            if (!CheatRegistry.TryGet(
                    SettingKey,
                    out CheatDefinition definition))
            {
                throw new InvalidOperationException(
                    "Не найдена настройка ежедневного влияния.");
            }

            _minAmount = definition.MinValue;
            _maxAmount = definition.MaxValue;

            _inputText = CheatSettings.GetInt(
                SettingKey,
                definition.DefaultValue
            ).ToString(CultureInfo.InvariantCulture);
        }

        [DataSourceProperty]
        public override bool IsDailyInfluenceInput => true;

        // Текст редактора не должен зависеть от сохранённой суммы:
        // пустое поле — допустимое промежуточное состояние.
        [DataSourceProperty]
        public string InputText
        {
            get => _inputText;

            set
            {
                string incoming = value ?? string.Empty;
                string displayed = incoming;

                if (int.TryParse(
                        incoming,
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out int amount) &&
                    amount >= _minAmount)
                {
                    if (amount > _maxAmount)
                    {
                        amount = _maxAmount;

                        displayed = amount.ToString(
                            CultureInfo.InvariantCulture);
                    }

                    if (CheatSettings.GetInt(SettingKey) != amount)
                    {
                        CheatSettings.SetInt(SettingKey, amount);
                    }
                }

                _inputText = displayed;

                // Не возвращаем введённый текст в редактор на каждом
                // символе: это сбрасывает позицию курсора и может
                // мешать полному удалению числа.
                // Обновление нужно только при нормализации суммы.
                if (displayed != incoming)
                {
                    OnPropertyChanged(nameof(InputText));
                }
            }
        }

        public override void ExecuteBeginHint()
        {
            InformationManager.ShowTooltip(
                typeof(string),
                "Дополнительное влияние клана игрока каждый игровой день. " +
                "Допустимый диапазон: " + _minAmount + "–" +
                _maxAmount + ". При 0 бонус отключён. " +
                "При удалении всего текста сохраняется последняя " +
                "корректная сумма до ввода нового значения.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}
