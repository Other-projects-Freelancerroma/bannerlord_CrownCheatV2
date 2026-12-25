using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class CharacterDeathManagerVM : ItemVM
    {
        private string _searchText = "";
        private int _selectedCategoryIndex;
        private int _selectedCharacterIndex = -1;
        private bool _refreshing;
        private Hero _pendingHero;

        private List<Hero> _allHeroes;

        public CharacterDeathManagerVM()
        {
            CategoryOptions = new MBBindingList<DropdownOptionVM>();
            CategoryOptions.Add(new DropdownOptionVM("Все персонажи"));
            CategoryOptions.Add(new DropdownOptionVM("Знатные"));
            CategoryOptions.Add(new DropdownOptionVM("Члены семьи"));
            CategoryOptions.Add(new DropdownOptionVM("Спутники"));
            CategoryOptions.Add(new DropdownOptionVM("Странники"));
            CategoryOptions.Add(new DropdownOptionVM("Влиятельные лица"));

            CharacterOptions = new MBBindingList<CharacterDeathOptionVM>();
            _allHeroes = CharacterDeathAction.GetHeroes();
            RefreshCharacters(null);
        }

        [DataSourceProperty]
        public override bool IsCharacterDeathManager => true;

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM> CategoryOptions { get; }

        [DataSourceProperty]
        public MBBindingList<CharacterDeathOptionVM> CharacterOptions { get; }

        [DataSourceProperty]
        public float CategoryDropdownHeight =>
            DropdownLayout.GetHeight(CategoryOptions.Count);

        [DataSourceProperty]
        public float CharacterDropdownHeight =>
            DropdownLayout.GetHeight(CharacterOptions.Count);

        [DataSourceProperty]
        public int SelectedCategoryIndex
        {
            get => _selectedCategoryIndex;
            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= CategoryOptions.Count ||
                    value == _selectedCategoryIndex)
                    return;

                Hero previous = SelectedHero;
                _selectedCategoryIndex = value;

                OnPropertyChanged(nameof(SelectedCategoryIndex));
                OnPropertyChanged(nameof(SelectedCategoryName));

                RefreshCharacters(previous);
            }
        }

        [DataSourceProperty]
        public string SelectedCategoryName =>
            CategoryOptions[_selectedCategoryIndex].Name;

        [DataSourceProperty]
        public string SearchText
        {
            get => _searchText;
            set
            {
                string text = value ?? "";

                if (_searchText == text)
                    return;

                Hero previous = SelectedHero;
                _searchText = text;

                OnPropertyChanged(nameof(SearchText));

                RefreshCharacters(previous);
            }
        }

        private CharacterDeathOptionVM SelectedOption =>
            _selectedCharacterIndex >= 0 &&
            _selectedCharacterIndex < CharacterOptions.Count
                ? CharacterOptions[_selectedCharacterIndex]
                : null;

        private Hero SelectedHero => SelectedOption?.Hero;

        [DataSourceProperty]
        public int SelectedCharacterIndex
        {
            get => _selectedCharacterIndex;
            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= CharacterOptions.Count ||
                    value == _selectedCharacterIndex)
                    return;

                _selectedCharacterIndex = value;
                _pendingHero = null;
                RefreshSelection();
            }
        }

        [DataSourceProperty]
        public string SelectedCharacterName =>
            SelectedOption?.Name ?? "Не найдено";

        [DataSourceProperty]
        public string CountText =>
            (_selectedCharacterIndex >= 0
                ? _selectedCharacterIndex + 1
                : 0) + " / " + CharacterOptions.Count;

        [DataSourceProperty]
        public string CurrentAgeText =>
            SelectedHero != null
                ? "Возраст: " + (int)SelectedHero.Age
                : "";

        [DataSourceProperty]
        public bool CanRequestDeath =>
            _pendingHero == null &&
            CharacterDeathAction.CanRequest(SelectedHero);

        [DataSourceProperty]
        public bool IsConfirmingDeath => _pendingHero != null;

        [DataSourceProperty]
        public bool ShowDeathButton => !IsConfirmingDeath;

        [DataSourceProperty]
        public string ConfirmationText =>
            _pendingHero != null
                ? "Подтвердить смерть: " + _pendingHero.Name + "?"
                : "";

        private bool MatchesCategory(Hero hero)
        {
            Clan clan = Clan.PlayerClan;

            bool isCompanion =
                clan != null && clan.Companions.Contains(hero);

            switch (_selectedCategoryIndex)
            {
                case 1:
                    return hero.IsLord;

                case 2:
                    return clan != null &&
                           clan.Heroes.Contains(hero) &&
                           !isCompanion;

                case 3:
                    return isCompanion;

                case 4:
                    return hero.IsWanderer && !isCompanion;

                case 5:
                    return hero.IsNotable;

                default:
                    return true;
            }
        }

        private void RefreshCharacters(Hero previous)
        {
            if (_refreshing)
                return;

            _pendingHero = null;
            _refreshing = true;

            try
            {
                _selectedCharacterIndex = -1;
                OnPropertyChanged(nameof(SelectedCharacterIndex));

                CharacterOptions.Clear();

                string query = _searchText.Trim();

                foreach (Hero hero in _allHeroes)
                {
                    if (!CharacterDeathAction.IsEligible(hero) ||
                        !MatchesCategory(hero))
                        continue;

                    var option = new CharacterDeathOptionVM(hero);

                    if (query.Length > 0 &&
                        option.Name.IndexOf(query,
                            StringComparison.CurrentCultureIgnoreCase) < 0)
                        continue;

                    CharacterOptions.Add(option);

                    if (hero == previous)
                        _selectedCharacterIndex = CharacterOptions.Count - 1;
                }

                if (_selectedCharacterIndex < 0 &&
                    CharacterOptions.Count > 0)
                    _selectedCharacterIndex = 0;
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(nameof(CharacterDropdownHeight));
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            OnPropertyChanged(nameof(SelectedCharacterIndex));
            OnPropertyChanged(nameof(SelectedCharacterName));
            OnPropertyChanged(nameof(CountText));
            OnPropertyChanged(nameof(CurrentAgeText));
            OnPropertyChanged(nameof(CanRequestDeath));
            OnPropertyChanged(nameof(IsConfirmingDeath));
            OnPropertyChanged(nameof(ShowDeathButton));
            OnPropertyChanged(nameof(ConfirmationText));
        }

        public void ExecuteRequestDeath()
        {
            if (!CanRequestDeath)
                return;

            _pendingHero = SelectedHero;
            RefreshSelection();
        }

        public void ExecuteCancelDeath()
        {
            _pendingHero = null;
            RefreshSelection();
        }

        public void ExecuteConfirmDeath()
        {
            Hero hero = _pendingHero;

            // Выбранный персонаж должен быть тем же самым,
            // для которого было запрошено подтверждение.
            if (hero == null || hero != SelectedHero)
            {
                ExecuteCancelDeath();
                return;
            }

            _pendingHero = null;

            CharacterDeathAction.Apply(hero);

            _allHeroes = CharacterDeathAction.GetHeroes();
            RefreshCharacters(hero);
        }
    }

    public sealed class CharacterDeathOptionVM : ViewModel
    {
        public Hero Hero { get; }

        public CharacterDeathOptionVM(Hero hero)
        {
            Hero = hero;
        }

        [DataSourceProperty]
        public string Name
        {
            get
            {
                string name = Hero.Name.ToString();

                if (Hero.Clan != null)
                    return name + " (" + Hero.Clan.Name + ")";

                if (Hero.StayingInSettlement != null)
                    return name + " (" + Hero.StayingInSettlement.Name + ")";

                return name;
            }
        }
    }
}
