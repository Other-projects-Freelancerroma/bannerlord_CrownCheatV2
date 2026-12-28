using System;
using System.Collections.Generic;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class WandererRefreshVM : ItemVM
    {
        private string _searchText = "";
        private int _selectedWandererIndex = -1;
        private bool _refreshing;

        public WandererRefreshVM()
        {
            WandererOptions =
                new MBBindingList<RecruitWandererVM>();

            Reload();
        }

        [DataSourceProperty]
        public override bool IsWandererRefresh => true;

        [DataSourceProperty]
        public MBBindingList<RecruitWandererVM> WandererOptions { get; }

        [DataSourceProperty]
        public float WandererDropdownHeight =>
            DropdownLayout.GetHeight(WandererOptions.Count);

        [DataSourceProperty]
        public string SearchText
        {
            get => _searchText;
            set
            {
                string text = value ?? "";

                if (_searchText == text)
                    return;

                _searchText = text;

                OnPropertyChanged(nameof(SearchText));

                RefreshWanderers();
            }
        }

        [DataSourceProperty]
        public int SelectedWandererIndex
        {
            get => _selectedWandererIndex;
            set
            {
                if (_refreshing)
                    return;

                if (value < 0 || value >= WandererOptions.Count)
                    return;

                if (_selectedWandererIndex == value)
                    return;

                _selectedWandererIndex = value;

                OnPropertyChanged(nameof(SelectedWandererIndex));
                OnPropertyChanged(nameof(SelectedWandererName));
                OnPropertyChanged(nameof(CountText));
                OnPropertyChanged(nameof(CanReplaceSelected));
            }
        }

        private RecruitWandererVM SelectedOption =>
            _selectedWandererIndex >= 0
            && _selectedWandererIndex < WandererOptions.Count
                ? WandererOptions[_selectedWandererIndex]
                : null;

        [DataSourceProperty]
        public string SelectedWandererName =>
            SelectedOption?.Name ?? (WandererRefreshAction.IsAvailable
                ? "Нет странников для замены" : "Функция недоступна");

        [DataSourceProperty]
        public string CountText =>
            (_selectedWandererIndex >= 0
                ? _selectedWandererIndex + 1
                : 0)
            + " / " + WandererOptions.Count;

        [DataSourceProperty]
        public string ReplaceableCountText => _candidates.Count.ToString();

        [DataSourceProperty]
        public bool CanReplaceSelected =>
            SelectedOption != null && WandererRefreshAction.CanRun();

        [DataSourceProperty]
        public bool CanReplaceAll =>
            _candidates.Count > 0 && WandererRefreshAction.CanRun();

        private List<Hero> _candidates = new List<Hero>();

        private void RefreshWanderers()
        {
            if (_refreshing)
                return;

            Hero previous = SelectedOption?.Hero;

            _refreshing = true;

            try
            {
                _selectedWandererIndex = -1;

                OnPropertyChanged(nameof(SelectedWandererIndex));

                WandererOptions.Clear();

                string query = _searchText.Trim();

                foreach (Hero hero
                         in _candidates)
                {
                    var option = new RecruitWandererVM(hero);

                    if (query.Length > 0
                        && option.Name.IndexOf(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) < 0)
                    {
                        continue;
                    }

                    WandererOptions.Add(option);

                    if (hero == previous)
                    {
                        _selectedWandererIndex =
                            WandererOptions.Count - 1;
                    }
                }

                if (_selectedWandererIndex < 0
                    && WandererOptions.Count > 0)
                {
                    _selectedWandererIndex = 0;
                }
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(nameof(SelectedWandererIndex));
            OnPropertyChanged(nameof(SelectedWandererName));
            OnPropertyChanged(nameof(CountText));
            OnPropertyChanged(nameof(ReplaceableCountText));
            OnPropertyChanged(nameof(CanReplaceSelected));
            OnPropertyChanged(nameof(CanReplaceAll));
            OnPropertyChanged(nameof(WandererDropdownHeight));
        }

        private void Reload()
        {
            _candidates = WandererRefreshAction.GetCandidates();
            RefreshWanderers();
        }

        public void ExecuteRefreshWandererList()
        {
            Reload();
        }

        public void ExecuteReplaceWanderer()
        {
            if (!CanReplaceSelected)
                return;

            Hero hero = SelectedOption.Hero;
            if (!WandererRefreshAction.GetCandidates().Contains(hero))
            {
                Reload();
                return;
            }

            Confirm(new List<Hero> { hero },
                $"Странник {hero.Name} навсегда покинет мир. " +
                "Игра попробует создать нового странника.");
        }

        public void ExecuteReplaceAllWanderers()
        {
            if (!CanReplaceAll)
                return;

            // Массовое действие намеренно не зависит от текста поиска.
            var snapshot = WandererRefreshAction.GetCandidates();
            if (snapshot.Count == 0)
            {
                Reload();
                return;
            }

            Confirm(snapshot,
                $"Обновить всех доступных свободных странников ({snapshot.Count})? " +
                "Они навсегда покинут мир. Нанятые спутники, защищённые " +
                "и квестовые персонажи не затрагиваются. " +
                "Действие не ограничено текущим поиском.");
        }

        private void Confirm(List<Hero> snapshot, string message)
        {
            Campaign campaign = Campaign.Current;
            InformationManager.ShowInquiry(new InquiryData(
                "Обновление странников", message,
                true, true, "Обновить", "Отмена",
                () =>
                {
                    if (Campaign.Current != campaign)
                        return;
                    WandererRefreshAction.Replace(snapshot);
                    Reload();
                }, null));
        }
    }
}
