using System;
using System.Collections.Generic;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class PersonalShipReserveVM : ItemVM
    {
        private readonly List<Ship> _activeShips =
            new List<Ship>();

        private readonly List<Ship> _reserveShips =
            new List<Ship>();

        private int _activeSelectedIndex;
        private int _reserveSelectedIndex;

        private bool _refreshing;

        public PersonalShipReserveVM()
        {
            ExecuteRefresh();
        }

        [DataSourceProperty]
        public override bool IsPersonalShipReserve => true;

        // ==========================================
        // СПИСКИ КОРАБЛЕЙ
        // ==========================================

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM> ActiveOptions { get; } =
            new MBBindingList<DropdownOptionVM>();

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM> ReserveOptions { get; } =
            new MBBindingList<DropdownOptionVM>();

        // ==========================================
        // ВЫБОР КОРАБЛЯ АКТИВНОГО ФЛОТА
        // ==========================================

        [DataSourceProperty]
        public int ActiveSelectedIndex
        {
            get => _activeSelectedIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= ActiveOptions.Count ||
                    value == _activeSelectedIndex)
                {
                    return;
                }

                _activeSelectedIndex = value;

                OnPropertyChanged(
                    nameof(ActiveSelectedIndex));

                OnPropertyChanged(
                    nameof(ActiveSelectedName));
            }
        }

        // ==========================================
        // ВЫБОР КОРАБЛЯ ИЗ РЕЗЕРВА
        // ==========================================

        [DataSourceProperty]
        public int ReserveSelectedIndex
        {
            get => _reserveSelectedIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= ReserveOptions.Count ||
                    value == _reserveSelectedIndex)
                {
                    return;
                }

                _reserveSelectedIndex = value;

                OnPropertyChanged(
                    nameof(ReserveSelectedIndex));

                OnPropertyChanged(
                    nameof(ReserveSelectedName));
            }
        }

        // ==========================================
        // НАЗВАНИЯ И РАЗМЕРЫ СПИСКОВ
        // ==========================================

        [DataSourceProperty]
        public string ActiveSelectedName =>
            SelectedName(
                ActiveOptions,
                _activeSelectedIndex);

        [DataSourceProperty]
        public string ReserveSelectedName =>
            SelectedName(
                ReserveOptions,
                _reserveSelectedIndex);

        [DataSourceProperty]
        public int ActiveDropdownHeight =>
            32 * Math.Max(
                1,
                Math.Min(6, ActiveOptions.Count));

        [DataSourceProperty]
        public int ReserveDropdownHeight =>
            32 * Math.Max(
                1,
                Math.Min(6, ReserveOptions.Count));

        [DataSourceProperty]
        public string ReserveCountText =>
            Math.Max(
                0,
                _reserveShips.Count - 1).ToString();

        // ==========================================
        // ПОЛУЧЕНИЕ НАЗВАНИЯ КОРАБЛЯ
        // ==========================================

        private static string SelectedName(
            MBBindingList<DropdownOptionVM> options,
            int index)
        {
            return index >= 0 &&
                   index < options.Count
                ? options[index].Name
                : "Выберите корабль";
        }

        // ==========================================
        // ЗАПОЛНЕНИЕ СПИСКА КОРАБЛЕЙ
        // ==========================================

        private static void Fill(
            List<Ship> target,
            MBBindingList<DropdownOptionVM> options,
            List<Ship> ships)
        {
            target.Clear();
            options.Clear();

            target.Add(null);

            options.Add(
                new DropdownOptionVM(
                    ships.Count == 0
                        ? "Нет кораблей"
                        : "Выберите корабль"));

            foreach (Ship ship in ships)
            {
                target.Add(ship);

                string name =
                    ship.Name?.ToString();

                if (string.IsNullOrWhiteSpace(name))
                {
                    name =
                        ship.ShipHull?.Name?.ToString()
                        ?? "Корабль";
                }

                options.Add(
                    new DropdownOptionVM(
                        (target.Count - 1) +
                        ". " +
                        name));
            }
        }

        // ==========================================
        // ПОЛУЧЕНИЕ ВЫБРАННОГО КОРАБЛЯ
        // ==========================================

        private static Ship SelectedShip(
            List<Ship> ships,
            int index)
        {
            return index > 0 &&
                   index < ships.Count
                ? ships[index]
                : null;
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СПИСКОВ
        // ==========================================

        public void ExecuteRefresh()
        {
            _refreshing = true;

            try
            {
                _activeSelectedIndex = 0;
                _reserveSelectedIndex = 0;

                Fill(
                    _activeShips,
                    ActiveOptions,
                    PersonalShipReserveAction
                        .GetActiveShips());

                Fill(
                    _reserveShips,
                    ReserveOptions,
                    PersonalShipReserveAction
                        .GetReserveShips());
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(
                nameof(ActiveSelectedIndex));

            OnPropertyChanged(
                nameof(ReserveSelectedIndex));

            OnPropertyChanged(
                nameof(ActiveSelectedName));

            OnPropertyChanged(
                nameof(ReserveSelectedName));

            OnPropertyChanged(
                nameof(ActiveDropdownHeight));

            OnPropertyChanged(
                nameof(ReserveDropdownHeight));

            OnPropertyChanged(
                nameof(ReserveCountText));
        }

        // ==========================================
        // ОТПРАВИТЬ КОРАБЛЬ В РЕЗЕРВ
        // ==========================================

        public void ExecuteStore()
        {
            Ship ship =
                SelectedShip(
                    _activeShips,
                    _activeSelectedIndex);

            PersonalShipReserveAction.Store(ship);

            ExecuteRefresh();
        }

        // ==========================================
        // ВЕРНУТЬ КОРАБЛЬ ИЗ РЕЗЕРВА
        // ==========================================

        public void ExecuteRetrieve()
        {
            Ship ship =
                SelectedShip(
                    _reserveShips,
                    _reserveSelectedIndex);

            PersonalShipReserveAction.Retrieve(ship);

            ExecuteRefresh();
        }

        // ==========================================
        // ВЕРНУТЬ ВСЕ КОРАБЛИ
        // ==========================================

        public void ExecuteTakeAll()
        {
            PersonalShipReserveAction.RetrieveAll();

            ExecuteRefresh();
        }
    }
}