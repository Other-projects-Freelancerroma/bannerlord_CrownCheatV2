using System;
using System.Collections.Generic;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class LordRelationManagerVM : ItemVM
    {
        private string _searchText = "";
        private string _relationInputText = "10";

        private int _selectedLordIndex = -1;
        private bool _refreshing;

        private List<Hero> _allLords;

        public LordRelationManagerVM()
        {
            LordOptions =
                new MBBindingList<LordRelationOptionVM>();

            _allLords =
                LordRelationAction.GetLords();

            RefreshLords();
        }

        [DataSourceProperty]
        public override bool IsLordRelationManager => true;

        [DataSourceProperty]
        public MBBindingList<LordRelationOptionVM> LordOptions
        {
            get;
        }

        // ==========================================
        // ВЫСОТА ВЫПАДАЮЩЕГО СПИСКА
        // ==========================================

        [DataSourceProperty]
        public float LordDropdownHeight =>
            DropdownLayout.GetHeight(
                LordOptions.Count);

        // ==========================================
        // ПОИСК
        // ==========================================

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

                OnPropertyChanged(
                    nameof(SearchText));

                RefreshLords();
            }
        }

        // ==========================================
        // ВЫБРАННЫЙ ПЕРСОНАЖ
        // ==========================================

        private LordRelationOptionVM SelectedOption =>
            _selectedLordIndex >= 0 &&
            _selectedLordIndex < LordOptions.Count
                ? LordOptions[_selectedLordIndex]
                : null;

        private Hero SelectedHero =>
            SelectedOption?.Hero;

        [DataSourceProperty]
        public bool HasSelectedHero =>
            LordRelationAction.IsEligible(
                SelectedHero);

        [DataSourceProperty]
        public int SelectedLordIndex
        {
            get => _selectedLordIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= LordOptions.Count ||
                    value == _selectedLordIndex)
                {
                    return;
                }

                _selectedLordIndex = value;

                RefreshSelection();
            }
        }

        [DataSourceProperty]
        public string SelectedLordName =>
            SelectedOption?.Name ??
            "Не найдено";

        [DataSourceProperty]
        public string CountText =>
            (_selectedLordIndex >= 0
                ? _selectedLordIndex + 1
                : 0)
            + " / " + LordOptions.Count;

        // ==========================================
        // ОТОБРАЖЕНИЕ ОТНОШЕНИЙ
        // ==========================================

        [DataSourceProperty]
        public string CurrentRelationText
        {
            get
            {
                if (!HasSelectedHero)
                    return "";

                return "(Текущие: " +
                       (int)SelectedHero.GetRelationWithPlayer() +
                       ")";
            }
        }

        // ==========================================
        // ПОЛЕ ВВОДА
        // ==========================================

        [DataSourceProperty]
        public string RelationInputText
        {
            get => _relationInputText;

            set
            {
                string text = value ?? "";

                if (_relationInputText == text)
                    return;

                _relationInputText = text;

                OnPropertyChanged(
                    nameof(RelationInputText));
            }
        }

        // ==========================================
        // ОБНОВЛЕНИЕ СПИСКА
        // ==========================================

        private void RefreshLords()
        {
            if (_refreshing)
                return;

            Hero previous = SelectedHero;

            _refreshing = true;

            try
            {
                _selectedLordIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedLordIndex));

                LordOptions.Clear();

                string query =
                    _searchText.Trim();

                foreach (Hero hero in _allLords)
                {
                    if (!LordRelationAction.IsEligible(hero))
                        continue;

                    var option =
                        new LordRelationOptionVM(hero);

                    // Поиск по имени персонажа
                    // и названию его клана.

                    if (query.Length > 0 &&
                        option.Name.IndexOf(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) < 0)
                    {
                        continue;
                    }

                    LordOptions.Add(option);

                    if (hero == previous)
                    {
                        _selectedLordIndex =
                            LordOptions.Count - 1;
                    }
                }

                if (_selectedLordIndex < 0 &&
                    LordOptions.Count > 0)
                {
                    _selectedLordIndex = 0;
                }
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(
                nameof(LordDropdownHeight));

            RefreshSelection();
        }

        private void RefreshSelection()
        {
            OnPropertyChanged(
                nameof(SelectedLordIndex));

            OnPropertyChanged(
                nameof(SelectedLordName));

            OnPropertyChanged(
                nameof(CountText));

            OnPropertyChanged(
                nameof(HasSelectedHero));

            OnPropertyChanged(
                nameof(CurrentRelationText));
        }

        // ==========================================
        // ПРИМЕНЕНИЕ ИЗМЕНЕНИЙ
        // ==========================================

        public void ExecuteApplyRelation()
        {
            if (!int.TryParse(
                RelationInputText,
                out int amount))
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите целое число, " +
                        "например 20 или -15."));

                return;
            }

            Hero hero = SelectedHero;

            LordRelationAction.ChangeRelation(
                hero,
                amount);

            if (!LordRelationAction.IsEligible(hero))
            {
                _allLords =
                    LordRelationAction.GetLords();

                RefreshLords();
            }
            else
            {
                RefreshSelection();
            }
        }
    }

    // ==============================================
    // ЭЛЕМЕНТ ВЫПАДАЮЩЕГО СПИСКА
    // ==============================================

    public sealed class LordRelationOptionVM : ViewModel
    {
        public Hero Hero { get; }

        public LordRelationOptionVM(Hero hero)
        {
            Hero = hero;
        }

        [DataSourceProperty]
        public string Name
        {
            get
            {
                string name =
                    Hero.Name.ToString();

                if (Hero.Clan != null)
                {
                    name += " (" +
                            Hero.Clan.Name +
                            ")";
                }

                return name;
            }
        }
    }
}