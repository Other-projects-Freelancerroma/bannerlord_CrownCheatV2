using System;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class WandererRecruiterVM : ItemVM
    {
        private string _searchText = "";
        private int _selectedWandererIndex = -1;
        private bool _refreshing;

        public WandererRecruiterVM()
        {
            WandererOptions =
                new MBBindingList<RecruitWandererVM>();

            RefreshWanderers();
        }

        [DataSourceProperty]
        public override bool IsWandererRecruiter => true;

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
            }
        }

        private RecruitWandererVM SelectedOption =>
            _selectedWandererIndex >= 0
            && _selectedWandererIndex < WandererOptions.Count
                ? WandererOptions[_selectedWandererIndex]
                : null;

        [DataSourceProperty]
        public string SelectedWandererName =>
            SelectedOption?.Name ?? "Нет странников";

        [DataSourceProperty]
        public string CountText =>
            (_selectedWandererIndex >= 0
                ? _selectedWandererIndex + 1
                : 0)
            + " / " + WandererOptions.Count;

        [DataSourceProperty]
        public string CompanionCountText
        {
            get
            {
                if (Campaign.Current == null)
                    return "0 / 0";

                Clan clan = Clan.PlayerClan;

                var model =
                    Campaign.Current.Models?.ClanTierModel;

                if (clan == null || model == null)
                    return "0 / 0";

                return clan.Companions.Count
                    + " / " + model.GetCompanionLimit(clan);
            }
        }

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
                         in CompanionRecruitAction.GetFreeWanderers())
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
            OnPropertyChanged(nameof(CompanionCountText));
            OnPropertyChanged(nameof(WandererDropdownHeight));
        }

        public void ExecuteRecruitWanderer()
        {
            Hero hero = SelectedOption?.Hero;

            CompanionRecruitAction.Recruit(hero);

            RefreshWanderers();
        }
    }

    public sealed class RecruitWandererVM : ViewModel
    {
        public Hero Hero { get; }

        public RecruitWandererVM(Hero hero)
        {
            Hero = hero;
        }

        [DataSourceProperty]
        public string Name
        {
            get
            {
                string name = Hero.Name.ToString();

                if (Hero.CurrentSettlement != null)
                {
                    name += " (" + Hero.CurrentSettlement.Name + ")";
                }

                return name;
            }
        }
    }
}