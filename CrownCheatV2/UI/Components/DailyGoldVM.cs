using System;
using System.Globalization;

using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    // Один элемент списка и одна звёздочка
    // для обеих настроек.
    public sealed class DailyGoldVM : ItemVM
    {
        private readonly int _minAmount;
        private readonly int _maxAmount;
        private string _inputText;

        public DailyGoldVM()
        {
            _name = "Динаров в день";

            if (!CheatRegistry.TryGet(
                    CheatKeys.CatalogDailyGoldAmount,
                    out CheatDefinition definition))
            {
                throw new InvalidOperationException(
                    "Не найдена настройка ежедневного дохода.");
            }

            _minAmount = definition.MinValue;
            _maxAmount = definition.MaxValue;

            _inputText = CheatSettings.GetInt(
                CheatKeys.CatalogDailyGoldAmount,
                definition.DefaultValue
            ).ToString(CultureInfo.InvariantCulture);
        }

        // ==========================================
        // ТИП ЭЛЕМЕНТА
        // ==========================================

        [DataSourceProperty]
        public override bool IsDailyGoldBlock => true;

        // ==========================================
        // ГАЛОЧКА
        // ==========================================

        [DataSourceProperty]
        public bool IsOn
        {
            get => CheatSettings.Get(
                CheatKeys.CatalogDailyGoldEnabled);

            set
            {
                if (IsOn == value)
                    return;

                CheatSettings.Set(
                    CheatKeys.CatalogDailyGoldEnabled,
                    value);

                OnPropertyChanged(nameof(IsOn));
                OnPropertyChanged(nameof(CanEditAmount));
            }
        }

        [DataSourceProperty]
        public bool CanEditAmount => IsOn;

        // ==========================================
        // ВВОД СУММЫ
        // ==========================================

        // Текст поля и сохранённая сумма —
        // разные значения.
        //
        // Пустой текст допустим во время
        // редактирования. Предыдущая корректная
        // сумма при этом сохраняется.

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

                    if (CheatSettings.GetInt(
                            CheatKeys.CatalogDailyGoldAmount)
                        != amount)
                    {
                        CheatSettings.SetInt(
                            CheatKeys.CatalogDailyGoldAmount,
                            amount);
                    }
                }

                bool changed = _inputText != displayed;

                _inputText = displayed;

                if (changed || displayed != incoming)
                {
                    OnPropertyChanged(
                        nameof(InputText));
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
                "Дополнительный ежедневный доход главного героя. " +
                "Учитывается в штатном расчёте финансов клана. " +
                "Введите сумму от " + _minAmount + " до " +
                _maxAmount + " динаров. Пустое поле при редактировании " +
                "не изменяет последнюю сохранённую сумму.");
        }

        public override void ExecuteEndHint()
        {
            InformationManager.HideTooltip();
        }
    }
}