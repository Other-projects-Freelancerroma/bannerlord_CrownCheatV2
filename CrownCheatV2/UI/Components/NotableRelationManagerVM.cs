using System;
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Collections.Generic;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class NotableRelationManagerVM : ItemVM
    {
        private string _searchText = "";
        private string _relationInputText = "10";

        private int _selectedNotableIndex = -1;
        private bool _refreshing;

        private int _selectedSettlementTypeIndex;

        private List<NotableRelationOptionVM> _allNotables;

        public NotableRelationManagerVM()
        {
            SettlementTypeOptions =
                new MBBindingList<DropdownOptionVM>();

            SettlementTypeOptions.Add(new DropdownOptionVM("Все поселения"));
            SettlementTypeOptions.Add(new DropdownOptionVM("Города"));
            SettlementTypeOptions.Add(new DropdownOptionVM("Деревни"));

            NotableOptions =
                new MBBindingList<NotableRelationOptionVM>();

            Stopwatch timer = Stopwatch.StartNew();

            _allNotables = GetOptions();

            long sourceMs = timer.ElapsedMilliseconds;

            RefreshNotables(true);

            CheatLogger.Info(
                $"UI World: Notables; count={_allNotables.Count}; " +
                $"source={sourceMs} ms; " +
                $"filter={timer.ElapsedMilliseconds - sourceMs} ms.");
        }

        [DataSourceProperty]
        public override bool IsNotableRelationManager => true;

        [DataSourceProperty]
        public MBBindingList<NotableRelationOptionVM> NotableOptions
        {
            get;
        }

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM> SettlementTypeOptions { get; }

        [DataSourceProperty]
        public float SettlementTypeDropdownHeight =>
            DropdownLayout.GetHeight(SettlementTypeOptions.Count);

        [DataSourceProperty]
        public int SelectedSettlementTypeIndex
        {
            get => _selectedSettlementTypeIndex;
            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= SettlementTypeOptions.Count ||
                    value == _selectedSettlementTypeIndex)
                    return;

                _selectedSettlementTypeIndex = value;
                OnPropertyChanged(nameof(SelectedSettlementTypeIndex));
                OnPropertyChanged(nameof(SelectedSettlementTypeName));
                RefreshNotables();
            }
        }

        [DataSourceProperty]
        public string SelectedSettlementTypeName =>
            SettlementTypeOptions[_selectedSettlementTypeIndex].Name;

        private static List<NotableRelationOptionVM> GetOptions()
        {
            var result = new List<NotableRelationOptionVM>();
            if (Campaign.Current == null || Hero.MainHero == null)
                return result;

            var seen = new HashSet<Hero>();

            foreach (Settlement settlement in Settlement.All)
            {
                if (!NotableRelationAction.IsSupportedSettlement(settlement))
                    continue;

                foreach (Hero hero in settlement.Notables)
                {
                    if (NotableRelationAction.IsEligible(hero) &&
                        seen.Add(hero))
                    {
                        result.Add(new NotableRelationOptionVM(hero, settlement));
                    }
                }
            }

            result.Sort((a, b) =>
            {
                int comparison = StringComparer.CurrentCultureIgnoreCase.Compare(
                    a.Name, b.Name);

                return comparison != 0
                    ? comparison
                    : StringComparer.Ordinal.Compare(a.Hero.StringId, b.Hero.StringId);
            });

            return result;
        }

        // ==========================================
        // ВЫСОТА ВЫПАДАЮЩЕГО СПИСКА
        // ==========================================

        [DataSourceProperty]
        public float NotableDropdownHeight =>
            DropdownLayout.GetHeight(
                NotableOptions.Count);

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

                RefreshNotables();
            }
        }

        // ==========================================
        // ВЫБРАННЫЙ ПЕРСОНАЖ
        // ==========================================

        private NotableRelationOptionVM SelectedOption =>
            _selectedNotableIndex >= 0 &&
            _selectedNotableIndex < NotableOptions.Count
                ? NotableOptions[_selectedNotableIndex]
                : null;

        private Hero SelectedHero =>
            SelectedOption?.Hero;

        [DataSourceProperty]
        public bool HasSelectedHero =>
            NotableRelationAction.IsEligible(
                SelectedHero);

        [DataSourceProperty]
        public int SelectedNotableIndex
        {
            get => _selectedNotableIndex;

            set
            {
                if (_refreshing ||
                    value < 0 ||
                    value >= NotableOptions.Count ||
                    value == _selectedNotableIndex)
                {
                    return;
                }

                _selectedNotableIndex = value;

                RefreshSelection();
            }
        }

        [DataSourceProperty]
        public string SelectedNotableName =>
            SelectedOption?.Name ??
            "Не найдено";

        [DataSourceProperty]
        public string CountText =>
            (_selectedNotableIndex >= 0
                ? _selectedNotableIndex + 1
                : 0)
            + " / " + NotableOptions.Count;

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

        private void RefreshNotables(bool sourceIsFresh = false)
        {
            if (_refreshing)
                return;

            Hero previous = SelectedHero;

            _refreshing = true;

            try
            {
                _selectedNotableIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedNotableIndex));

                NotableOptions.Clear();

                string query =
                    _searchText.Trim();

                foreach (NotableRelationOptionVM option in _allNotables)
                {
                    Hero hero = option.Hero;

                    if (!sourceIsFresh &&
                        !NotableRelationAction.IsEligible(hero))
                        continue;

                    if (_selectedSettlementTypeIndex == 1 &&
                        !option.Settlement.IsTown)
                        continue;

                    if (_selectedSettlementTypeIndex == 2 &&
                        !option.Settlement.IsVillage)
                        continue;

                    // Поиск по имени персонажа
                    // и названию поселения.

                    if (query.Length > 0 &&
                        option.Name.IndexOf(
                            query,
                            StringComparison.CurrentCultureIgnoreCase) < 0)
                    {
                        continue;
                    }

                    NotableOptions.Add(option);

                    if (hero == previous)
                    {
                        _selectedNotableIndex =
                            NotableOptions.Count - 1;
                    }
                }

                if (_selectedNotableIndex < 0 &&
                    NotableOptions.Count > 0)
                {
                    _selectedNotableIndex = 0;
                }
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(
                nameof(NotableDropdownHeight));

            RefreshSelection();
        }

        private void RefreshSelection()
        {
            OnPropertyChanged(
                nameof(SelectedNotableIndex));

            OnPropertyChanged(
                nameof(SelectedNotableName));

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

            NotableRelationAction.ChangeRelation(
                hero,
                amount);

            if (!NotableRelationAction.IsEligible(hero))
            {
                _allNotables = GetOptions();

                RefreshNotables(true);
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

    public sealed class NotableRelationOptionVM : ViewModel
    {
        public Hero Hero { get; }

        public Settlement Settlement { get; }

        public NotableRelationOptionVM(Hero hero, Settlement settlement)
        {
            Hero = hero;
            Settlement = settlement;

            string name = hero.Name.ToString();

            if (settlement != null)
                name += " (" + settlement.Name + ")";

            Name = name;
        }

        [DataSourceProperty]
        public string Name { get; }
    }
}