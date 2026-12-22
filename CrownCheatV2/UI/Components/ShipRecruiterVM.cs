using System;
using System.Collections.Generic;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ShipRecruiterVM : ItemVM
    {
        private static string _lastCultureId;

        private static string _lastShipId;

        private static int _lastClassIndex;

        private readonly List<CultureObject> _cultures =
            new List<CultureObject>();

        private readonly List<ShipHull> _ships =
            new List<ShipHull>();

        private int _selectedCultureIndex;

        private int _selectedClassIndex;

        private int _selectedShipIndex;

        private bool _refreshing;

        private string _countText =
            ShipRecruitAction.DefaultCount.ToString();

        public ShipRecruiterVM()
        {
            CultureOptions =
                new MBBindingList<DropdownOptionVM>();

            ClassOptions =
                new MBBindingList<DropdownOptionVM>();

            ShipOptions =
                new MBBindingList<DropdownOptionVM>();

            ClassOptions.Add(
                new DropdownOptionVM("Все классы"));

            ClassOptions.Add(
                new DropdownOptionVM("Лёгкие"));

            ClassOptions.Add(
                new DropdownOptionVM("Средние"));

            ClassOptions.Add(
                new DropdownOptionVM("Тяжёлые"));

            BuildCultures();

            _selectedClassIndex =
                Math.Max(
                    0,
                    Math.Min(
                        ClassOptions.Count - 1,
                        _lastClassIndex));

            RefreshShips();
        }

        // ==========================================
        // ЭЛЕМЕНТЫ ИНТЕРФЕЙСА
        // ==========================================

        [DataSourceProperty]
        public override bool IsShipRecruiter => true;

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM>
            CultureOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM>
            ClassOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM>
            ShipOptions
        { get; }

        [DataSourceProperty]
        public float CultureDropdownHeight =>
            DropdownLayout.GetHeight(
                CultureOptions.Count);

        [DataSourceProperty]
        public float ClassDropdownHeight =>
            DropdownLayout.GetHeight(
                ClassOptions.Count);

        [DataSourceProperty]
        public float ShipDropdownHeight =>
            DropdownLayout.GetHeight(
                ShipOptions.Count);

        // ==========================================
        // ВЫБОР КУЛЬТУРЫ
        // ==========================================

        [DataSourceProperty]
        public int SelectedCultureIndex
        {
            get => _selectedCultureIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= CultureOptions.Count ||
                    value == _selectedCultureIndex)
                {
                    return;
                }

                _selectedCultureIndex = value;

                _lastCultureId =
                    SelectedCulture?.StringId;

                OnPropertyChanged(
                    nameof(SelectedCultureIndex));

                OnPropertyChanged(
                    nameof(SelectedCultureName));

                RefreshShips();
            }
        }

        [DataSourceProperty]
        public string SelectedCultureName =>
            GetOptionName(
                CultureOptions,
                SelectedCultureIndex);

        private CultureObject SelectedCulture
        {
            get
            {
                int index = SelectedCultureIndex;

                if (index < 0 ||
                    index >= _cultures.Count)
                {
                    return null;
                }

                return _cultures[index];
            }
        }

        private void BuildCultures()
        {
            _cultures.Clear();

            CultureOptions.Clear();

            // Нулевой элемент означает,
            // что фильтр культуры не применяется.

            _cultures.Add(null);

            CultureOptions.Add(
                new DropdownOptionVM(
                    "Все культуры"));

            _selectedCultureIndex = 0;

            try
            {
                foreach (CultureObject culture
                    in ShipRecruitAction.GetCultures())
                {
                    _cultures.Add(culture);

                    CultureOptions.Add(
                        new DropdownOptionVM(
                            culture.Name.ToString()));

                    if (culture.StringId ==
                        _lastCultureId)
                    {
                        _selectedCultureIndex =
                            _cultures.Count - 1;
                    }
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to build ship cultures.",
                    exception);
            }
        }

        // ==========================================
        // ВЫБОР КЛАССА
        // ==========================================

        [DataSourceProperty]
        public int SelectedClassIndex
        {
            get => _selectedClassIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= ClassOptions.Count ||
                    value == _selectedClassIndex)
                {
                    return;
                }

                _selectedClassIndex = value;

                _lastClassIndex = value;

                OnPropertyChanged(
                    nameof(SelectedClassIndex));

                OnPropertyChanged(
                    nameof(SelectedClassName));

                RefreshShips();
            }
        }

        [DataSourceProperty]
        public string SelectedClassName =>
            GetOptionName(
                ClassOptions,
                SelectedClassIndex);

        private ShipHull.ShipType? SelectedClass
        {
            get
            {
                switch (SelectedClassIndex)
                {
                    case 1:
                        return ShipHull.ShipType.Light;

                    case 2:
                        return ShipHull.ShipType.Medium;

                    case 3:
                        return ShipHull.ShipType.Heavy;

                    default:
                        return null;
                }
            }
        }

        // ==========================================
        // ВЫБОР КОРАБЛЯ
        // ==========================================

        [DataSourceProperty]
        public int SelectedShipIndex
        {
            get => _selectedShipIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= ShipOptions.Count ||
                    value == _selectedShipIndex)
                {
                    return;
                }

                _selectedShipIndex = value;

                if (SelectedShip != null)
                {
                    _lastShipId =
                        SelectedShip.StringId;
                }

                OnPropertyChanged(
                    nameof(SelectedShipIndex));

                OnPropertyChanged(
                    nameof(SelectedShipName));

                OnPropertyChanged(
                    nameof(CanAddShips));
            }
        }

        [DataSourceProperty]
        public string SelectedShipName =>
            GetOptionName(
                ShipOptions,
                SelectedShipIndex);

        [DataSourceProperty]
        public bool HasShips =>
            _ships.Count > 0;

        private ShipHull SelectedShip
        {
            get
            {
                int index = SelectedShipIndex;

                if (index < 0 ||
                    index >= _ships.Count)
                {
                    return null;
                }

                return _ships[index];
            }
        }

        private void RefreshShips()
        {
            if (_refreshing)
                return;

            _refreshing = true;

            string previousShipId =
                SelectedShip?.StringId ??
                _lastShipId;

            try
            {
                _ships.Clear();

                ShipOptions.Clear();

                _selectedShipIndex = 0;

                foreach (ShipHull hull
                    in ShipRecruitAction.GetShips(
                        SelectedCulture,
                        SelectedClass))
                {
                    _ships.Add(hull);

                    ShipOptions.Add(
                        new DropdownOptionVM(
                            hull.Name.ToString()));

                    if (hull.StringId ==
                        previousShipId)
                    {
                        _selectedShipIndex =
                            _ships.Count - 1;
                    }
                }
            }
            catch (Exception exception)
            {
                _ships.Clear();

                ShipOptions.Clear();

                _selectedShipIndex = 0;

                CheatLogger.Error(
                    "Failed to refresh ship catalog.",
                    exception);
            }
            finally
            {
                if (ShipOptions.Count == 0)
                {
                    ShipOptions.Add(
                        new DropdownOptionVM(
                            "Нет подходящих кораблей"));
                }

                if (SelectedShip != null)
                {
                    _lastShipId =
                        SelectedShip.StringId;
                }

                OnPropertyChanged(
                    nameof(SelectedShipIndex));

                OnPropertyChanged(
                    nameof(SelectedShipName));

                OnPropertyChanged(
                    nameof(ShipDropdownHeight));

                OnPropertyChanged(
                    nameof(HasShips));

                OnPropertyChanged(
                    nameof(CanAddShips));

                _refreshing = false;
            }
        }

        // ==========================================
        // КОЛИЧЕСТВО
        // ==========================================

        [DataSourceProperty]
        public string CountText
        {
            get => _countText;

            set
            {
                string text =
                    value ?? string.Empty;

                if (_countText == text)
                    return;

                _countText = text;

                OnPropertyChanged(
                    nameof(CountText));

                OnPropertyChanged(
                    nameof(CanAddShips));
            }
        }

        private bool TryGetCount(out int count)
        {
            return int.TryParse(
                       CountText,
                       out count) &&
                   count >= 1 &&
                   count <= ShipRecruitAction.MaxCount;
        }

        [DataSourceProperty]
        public string FleetCountText =>
            ShipRecruitAction.GetFleetCount().ToString();

        [DataSourceProperty]
        public bool CanAddShips =>
            SelectedShip != null &&
            TryGetCount(out _) &&
            ShipRecruitAction.CanRecruit();

        // ==========================================
        // ДОБАВЛЕНИЕ КОРАБЛЕЙ
        // ==========================================

        public void ExecuteAddShips()
        {
            if (!CanAddShips ||
                !TryGetCount(out int count))
            {
                return;
            }

            ShipHull hull =
                SelectedShip;

            if (hull == null)
                return;

            ShipRecruitAction.AddShips(
                hull,
                count);

            OnPropertyChanged(
                nameof(FleetCountText));

            OnPropertyChanged(
                nameof(CanAddShips));
        }

        // ==========================================
        // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
        // ==========================================

        private static string GetOptionName(
            MBBindingList<DropdownOptionVM> options,
            int index)
        {
            if (index < 0 ||
                index >= options.Count)
            {
                return "Нет вариантов";
            }

            return options[index].Name;
        }
    }
}