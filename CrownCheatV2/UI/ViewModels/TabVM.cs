using System;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public enum CheatTabId
    {
        Player = 0,
        Party = 1,
        Clan = 2,
        Kingdom = 3,
        World = 5,
        Battle = 6,
        Naval = 7,
        Settings = 8,
        Catalog = 9,
        Smithing = 10,
        Favorites = 11,
        Search = 12,
        Notes = 13
    }

    public class TabVM : ViewModel
    {
        private readonly Action<TabVM> _onSelect;

        private bool _isSelected;
        private int _activeCount;

        // ==========================================
        // КОНСТРУКТОР
        // ==========================================

        public TabVM(
            CheatTabId id,
            string name,
            Action<TabVM> onSelect)
        {
            Id = id;
            Name = name;
            _onSelect = onSelect;
        }

        // ==========================================
        // СВОЙСТВА ВКЛАДКИ
        // ==========================================

        public CheatTabId Id { get; }

        [DataSourceProperty]
        public string Name { get; }

        [DataSourceProperty]
        public string ActiveCountText => _activeCount.ToString();

        [DataSourceProperty]
        public bool HasActiveCount => _activeCount > 0;

        internal void SetActiveCount(int count)
        {
            if (_activeCount == count)
                return;

            _activeCount = count;
            OnPropertyChanged(nameof(ActiveCountText));
            OnPropertyChanged(nameof(HasActiveCount));
        }

        [DataSourceProperty]
        public bool IsSelected
        {
            get => _isSelected;

            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;

                    OnPropertyChanged(
                        nameof(IsSelected));
                }
            }
        }

        // ==========================================
        // ВЫБОР ВКЛАДКИ
        // ==========================================

        public void ExecuteSelect()
        {
            _onSelect?.Invoke(this);
        }
    }
}