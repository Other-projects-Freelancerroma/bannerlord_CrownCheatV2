using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    // Один элемент списка и одна звёздочка для обеих настроек.
    public sealed class DailyGoldVM : SliderVM
    {
        public DailyGoldVM()
            : base(
                "Динаров в день",
                "Дополнительный ежедневный доход главного героя. " +
                "Учитывается в штатном расчёте финансов клана. " +
                "Для начисления включите галочку.",
                CheatKeys.CatalogDailyGoldAmount)
        {
        }

        [DataSourceProperty]
        public override bool IsSlider => false;

        [DataSourceProperty]
        public override bool IsDailyGoldBlock => true;

        [DataSourceProperty]
        public bool IsOn
        {
            get => CheatSettings.Get(CheatKeys.CatalogDailyGoldEnabled);
            set
            {
                if (IsOn == value)
                    return;

                CheatSettings.Set(CheatKeys.CatalogDailyGoldEnabled, value);
                OnPropertyChanged(nameof(IsOn));
                OnPropertyChanged(nameof(CanEditAmount));
            }
        }

        [DataSourceProperty]
        public bool CanEditAmount => IsOn;
    }
}
