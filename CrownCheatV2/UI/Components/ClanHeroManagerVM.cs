using System;

using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanHeroManagerVM : ItemVM
    {
        private readonly bool _companions;
        private int _selectedCompanionIndex = -1;
        private bool _refreshing;
        private string _targetAgeText = "";
        private string _relationInputText = "10";

        public ClanHeroManagerVM(bool companions)
        {
            _companions = companions;

            CompanionOptions =
                new MBBindingList<ClanHeroOptionVM>();

            RefreshHeroes();
        }

        [DataSourceProperty]
        public override bool IsCompanionAgeManager => true;

        [DataSourceProperty]
        public override string SelectorLabel =>
            _companions ? "Спутник" : "Член семьи";

        [DataSourceProperty]
        public MBBindingList<ClanHeroOptionVM> CompanionOptions { get; }

        [DataSourceProperty]
        public float ClanHeroDropdownHeight =>
            DropdownLayout.GetHeight(CompanionOptions.Count);

        private Hero SelectedHero =>
            _selectedCompanionIndex >= 0
            && _selectedCompanionIndex < CompanionOptions.Count
                ? CompanionOptions[_selectedCompanionIndex].Hero
                : null;

        [DataSourceProperty]
        public bool HasSelectedHero => SelectedHero != null;

        [DataSourceProperty]
        public int SelectedCompanionIndex
        {
            get => _selectedCompanionIndex;
            set
            {
                if (_refreshing
                    || value < 0
                    || value >= CompanionOptions.Count
                    || value == _selectedCompanionIndex)
                {
                    return;
                }

                _selectedCompanionIndex = value;
                RefreshSelection();
            }
        }

        [DataSourceProperty]
        public string SelectedCompanionName =>
            SelectedHero?.Name.ToString()
            ?? (_companions ? "Нет спутников" : "Нет членов семьи");

        [DataSourceProperty]
        public string TargetAgeText
        {
            get => _targetAgeText;
            set
            {
                string text = value ?? "";

                if (_targetAgeText == text)
                    return;

                _targetAgeText = text;
                OnPropertyChanged(nameof(TargetAgeText));
            }
        }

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
                OnPropertyChanged(nameof(RelationInputText));
            }
        }

        [DataSourceProperty]
        public string CurrentAgeText =>
            SelectedHero == null
                ? ""
                : "(Текущий: " + (int)SelectedHero.Age + ")";

        [DataSourceProperty]
        public string CurrentRelationText =>
            SelectedHero == null
                ? ""
                : "(Текущие: "
                    + (int)SelectedHero.GetRelationWithPlayer() + ")";

        private void RefreshHeroes()
        {
            if (_refreshing)
                return;

            Hero previous = SelectedHero;
            _refreshing = true;

            try
            {
                _selectedCompanionIndex = -1;

                OnPropertyChanged(nameof(SelectedCompanionIndex));

                CompanionOptions.Clear();

                foreach (Hero hero
                         in ClanHeroAction.GetHeroes(_companions))
                {
                    CompanionOptions.Add(new ClanHeroOptionVM(hero));

                    if (hero == previous)
                    {
                        _selectedCompanionIndex =
                            CompanionOptions.Count - 1;
                    }
                }

                if (_selectedCompanionIndex < 0
                    && CompanionOptions.Count > 0)
                {
                    _selectedCompanionIndex = 0;
                }
            }
            finally
            {
                _refreshing = false;
            }

            OnPropertyChanged(nameof(ClanHeroDropdownHeight));
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            OnPropertyChanged(nameof(SelectedCompanionIndex));
            OnPropertyChanged(nameof(SelectedCompanionName));
            OnPropertyChanged(nameof(HasSelectedHero));

            RefreshHeroValues();

            TargetAgeText = SelectedHero == null
                ? ""
                : ((int)SelectedHero.Age).ToString();
        }

        private void RefreshHeroValues()
        {
            OnPropertyChanged(nameof(CurrentAgeText));
            OnPropertyChanged(nameof(CurrentRelationText));
        }

        public void ExecuteApplyAge()
        {
            if (!int.TryParse(TargetAgeText, out int age))
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите целый возраст от 20 до 100."));

                return;
            }

            Hero hero = SelectedHero;

            ClanHeroAction.SetAge(hero, _companions, age);

            if (!ClanHeroAction.IsEligible(hero, _companions))
                RefreshHeroes();
            else
                RefreshHeroValues();
        }

        public void ExecuteApplyRelation()
        {
            if (!int.TryParse(RelationInputText, out int amount))
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите целое число, например 20 или -15."));

                return;
            }

            Hero hero = SelectedHero;

            ClanHeroAction.ChangeRelation(
                hero,
                _companions,
                amount);

            if (!ClanHeroAction.IsEligible(hero, _companions))
                RefreshHeroes();
            else
                RefreshHeroValues();
        }
    }

    public sealed class ClanHeroOptionVM : ViewModel
    {
        public Hero Hero { get; }

        public ClanHeroOptionVM(Hero hero)
        {
            Hero = hero;
        }

        [DataSourceProperty]
        public string Name => Hero.Name.ToString();
    }
}