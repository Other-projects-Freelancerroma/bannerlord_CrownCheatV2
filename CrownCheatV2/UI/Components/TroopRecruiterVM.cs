using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class TroopRecruiterVM : ItemVM
    {
        private int _selectedCultureIndex = -1;
        private int _selectedTroopIndex = -1;

        private bool _refreshingTroops;
        private string _countText = "1";

        public TroopRecruiterVM()
        {
            CultureOptions = new MBBindingList<RecruitCultureVM>();
            TroopOptions = new MBBindingList<RecruitTroopVM>();

            foreach (CultureObject culture
                     in TroopRecruitAction.GetCultures())
            {
                CultureOptions.Add(
                    new RecruitCultureVM(culture));
            }

            CultureObject preferred = Campaign.Current != null
                ? Hero.MainHero?.Culture
                : null;

            int selected = CultureOptions.Count > 0 ? 0 : -1;

            for (int i = 0; i < CultureOptions.Count; i++)
            {
                if (CultureOptions[i].Culture == preferred)
                {
                    selected = i;
                    break;
                }
            }

            SelectedCultureIndex = selected;
        }

        [DataSourceProperty]
        public override bool IsTroopRecruiter => true;

        [DataSourceProperty]
        public MBBindingList<RecruitCultureVM> CultureOptions { get; }

        [DataSourceProperty]
        public MBBindingList<RecruitTroopVM> TroopOptions { get; }

        [DataSourceProperty]
        public float CultureDropdownHeight =>
            DropdownLayout.GetHeight(CultureOptions.Count);

        [DataSourceProperty]
        public float TroopDropdownHeight =>
            DropdownLayout.GetHeight(TroopOptions.Count);

        [DataSourceProperty]
        public int SelectedCultureIndex
        {
            get => _selectedCultureIndex;
            set
            {
                if (value < 0 || value >= CultureOptions.Count)
                    return;

                if (_selectedCultureIndex == value)
                    return;

                _selectedCultureIndex = value;

                RefreshTroops();

                OnPropertyChanged(nameof(SelectedCultureIndex));
                OnPropertyChanged(nameof(SelectedCultureName));
            }
        }

        [DataSourceProperty]
        public int SelectedTroopIndex
        {
            get => _selectedTroopIndex;
            set
            {
                if (_refreshingTroops)
                    return;

                if (value < 0 || value >= TroopOptions.Count)
                    return;

                if (_selectedTroopIndex == value)
                    return;

                _selectedTroopIndex = value;

                OnPropertyChanged(nameof(SelectedTroopIndex));
                OnPropertyChanged(nameof(SelectedTroopName));
            }
        }

        [DataSourceProperty]
        public string SelectedCultureName =>
            _selectedCultureIndex >= 0
            && _selectedCultureIndex < CultureOptions.Count
                ? CultureOptions[_selectedCultureIndex].Name
                : "Нет культур";

        [DataSourceProperty]
        public string SelectedTroopName =>
            _selectedTroopIndex >= 0
            && _selectedTroopIndex < TroopOptions.Count
                ? TroopOptions[_selectedTroopIndex].Name
                : "Нет бойцов";

        [DataSourceProperty]
        public string CountText
        {
            get => _countText;
            set
            {
                if (_countText == value)
                    return;

                _countText = value;
                OnPropertyChanged(nameof(CountText));
            }
        }

        private void RefreshTroops()
        {
            _refreshingTroops = true;

            try
            {
                _selectedTroopIndex = -1;

                OnPropertyChanged(nameof(SelectedTroopIndex));

                TroopOptions.Clear();

                CultureObject culture =
                    CultureOptions[_selectedCultureIndex].Culture;

                foreach (CharacterObject troop
                         in TroopRecruitAction.GetTroops(culture))
                {
                    TroopOptions.Add(
                        new RecruitTroopVM(troop));
                }

                _selectedTroopIndex =
                    TroopOptions.Count > 0 ? 0 : -1;
            }
            finally
            {
                _refreshingTroops = false;
            }

            OnPropertyChanged(nameof(SelectedTroopIndex));
            OnPropertyChanged(nameof(SelectedTroopName));
            OnPropertyChanged(nameof(TroopDropdownHeight));
        }

        public void ExecuteAddTroops()
        {
            CharacterObject troop = null;

            if (_selectedTroopIndex >= 0
                && _selectedTroopIndex < TroopOptions.Count)
            {
                troop = TroopOptions[_selectedTroopIndex].Troop;
            }

            if (!int.TryParse(CountText, out int count))
                count = 0;

            TroopRecruitAction.Recruit(troop, count);
        }
    }

    public sealed class RecruitCultureVM : ViewModel
    {
        public CultureObject Culture { get; }

        public RecruitCultureVM(CultureObject culture)
        {
            Culture = culture;
        }

        [DataSourceProperty]
        public string Name => Culture.Name.ToString();
    }

    public sealed class RecruitTroopVM : ViewModel
    {
        public CharacterObject Troop { get; }

        public RecruitTroopVM(CharacterObject troop)
        {
            Troop = troop;
        }

        [DataSourceProperty]
        public string Name =>
            Troop.Name.ToString() + " (T" + Troop.Tier + ")";
    }
}