using System;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public enum CheatTabId
    {
        Player,
        Party,
        Clan,
        Kingdom,
        Settlement,
        World,
        Battle,
        Naval,
        Settings,
        Catalog
    }

    public class TabVM : ViewModel
    {
        private readonly Action<TabVM> _onSelect;

        private bool _isSelected;

        public TabVM(
            CheatTabId id,
            string name,
            Action<TabVM> onSelect)
        {
            Id = id;
            Name = name;
            _onSelect = onSelect;
        }

        public CheatTabId Id { get; }

        [DataSourceProperty]
        public string Name { get; }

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

        public void ExecuteSelect()
        {
            _onSelect?.Invoke(this);
        }
    }
}