using System;
using System.Linq;

using CrownCheatV2.Logic.Actions;
using CrownCheatV2.Core;
using CrownCheatV2.Logic.Behaviors;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanHeroManagerVM : ItemVM
    {
        private readonly bool _companions;
        private int _selectedCompanionIndex = -1;
        private bool _refreshing;
        private bool _showSkills;
        private string _targetAgeText = "";
        private string _relationInputText = "10";

        public ClanHeroManagerVM(bool companions)
        {
            _companions = companions;

            CompanionOptions =
                new MBBindingList<ClanHeroOptionVM>();

            ActiveClanProtection =
                new MBBindingList<ClanProtectionRowVM>();

            DevelopmentItems = new MBBindingList<ItemVM>();
            SkillRows = new MBBindingList<ClanSkillRowVM>();

            DevelopmentItems.Add(new CharacterPointsVM(
                "Очки атрибутов", amount =>
                    CharacterPointsAction.AddAttributePoints(SelectedHero, amount)));

            DevelopmentItems.Add(new CharacterPointsVM(
                "Очки фокуса", amount =>
                    CharacterPointsAction.AddFocusPoints(SelectedHero, amount)));

            DevelopmentItems.Add(new ClanSkillLevelVM(
                () => SelectedHero, RefreshSkillRows));

            DevelopmentItems.Add(new SkillPerkResetVM(() => SelectedHero));
            DevelopmentItems.Add(new PairedPerksVM(() => SelectedHero));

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

        [DataSourceProperty]
        public bool CanChangeClanAgeProtection =>
            HasSelectedHero &&
            ClanAgeProtection.IsAvailable &&
            GameStateManager.Current?.ActiveState is MapState;

        [DataSourceProperty]
        public bool CanChangeClanOldAgeProtection =>
            CanChangeClanAgeProtection &&
            PatchManager.IsPlayerIllnessAvailable;

        [DataSourceProperty]
        public bool CanResetClanProtection =>
            ClanAgeProtection.IsAvailable &&
            GameStateManager.Current?.ActiveState is MapState;

        [DataSourceProperty]
        public bool IsClanNoAging
        {
            get => ClanAgeProtection.IsNoAging(SelectedHero);
            set
            {
                if (_refreshing || !CanChangeClanAgeProtection ||
                    value == IsClanNoAging)
                    return;

                if (!ClanAgeProtection.SetNoAging(SelectedHero, value))
                    ShowProtectionSaveWarning();

                RefreshProtection();
                RefreshHeroValues();
            }
        }

        [DataSourceProperty]
        public bool IsClanNoOldAgeDeath
        {
            get => ClanAgeProtection.IsNoOldAgeDeath(SelectedHero);
            set
            {
                if (_refreshing || !CanChangeClanOldAgeProtection ||
                    value == IsClanNoOldAgeDeath)
                    return;

                if (!ClanAgeProtection.SetNoOldAgeDeath(SelectedHero, value))
                    ShowProtectionSaveWarning();

                RefreshProtection();
            }
        }

        [DataSourceProperty]
        public MBBindingList<ClanProtectionRowVM> ActiveClanProtection
        {
            get;
        }

        [DataSourceProperty]
        public string ClanProtectionSummary =>
            !ClanAgeProtection.IsAvailable
                ? "Индивидуальная защита недоступна"
                : ActiveClanProtection.Count == 0
                    ? "Активная защита: нет"
                    : "Защищённые персонажи: " + ActiveClanProtection.Count;

        private void RefreshProtection()
        {
            bool oldRefreshing = _refreshing;
            _refreshing = true;

            try
            {
                ActiveClanProtection.Clear();

                foreach (Hero hero in ClanHeroAction.GetHeroes(_companions))
                {
                    bool noAging = ClanAgeProtection.IsNoAging(hero);
                    bool noDeath = ClanAgeProtection.IsNoOldAgeDeath(hero);

                    if (noAging || noDeath)
                    {
                        ActiveClanProtection.Add(
                            new ClanProtectionRowVM(
                                hero.Name.ToString(),
                                noAging,
                                noDeath));
                    }
                }

                OnPropertyChanged(nameof(IsClanNoAging));
                OnPropertyChanged(nameof(IsClanNoOldAgeDeath));
                OnPropertyChanged(nameof(CanChangeClanAgeProtection));
                OnPropertyChanged(nameof(CanChangeClanOldAgeProtection));
                OnPropertyChanged(nameof(CanResetClanProtection));
                OnPropertyChanged(nameof(ClanProtectionSummary));
            }
            finally
            {
                _refreshing = oldRefreshing;
            }
        }

        public void ExecuteResetClanProtection()
        {
            if (!CanResetClanProtection)
                return;

            if (!ClanAgeProtection.ResetGroup(_companions))
                ShowProtectionSaveWarning();

            RefreshProtection();
            RefreshHeroValues();
        }

        private static void ShowProtectionSaveWarning()
        {
            InformationManager.DisplayMessage(
                new InformationMessage(
                    "Не удалось сохранить индивидуальные настройки. " +
                    "Проверьте журнал мода."));
        }

        [DataSourceProperty]
        public MBBindingList<ItemVM> DevelopmentItems { get; }

        [DataSourceProperty]
        public MBBindingList<ClanSkillRowVM> SkillRows { get; }

        [DataSourceProperty]
        public bool ShowSkills => _showSkills && HasSelectedHero;

        [DataSourceProperty]
        public string SkillListButtonText =>
            _showSkills ? "Скрыть" : "Показать";

        [DataSourceProperty]
        public bool CanDevelopSelectedHero =>
            HeroDevelopmentAction.CanDevelop(SelectedHero) &&
            ClanHeroAction.IsEligible(SelectedHero, _companions);

        public void ExecuteToggleSkills()
        {
            if (!HasSelectedHero)
                return;

            _showSkills = !_showSkills;
            RefreshSkillRows();

            OnPropertyChanged(nameof(ShowSkills));
            OnPropertyChanged(nameof(SkillListButtonText));
        }

        private void RefreshSkillRows()
        {
            SkillRows.Clear();

            Hero hero = SelectedHero;

            if (!ShowSkills || hero == null || Game.Current == null)
                return;

            var groups = Game.Current.ObjectManager
                .GetObjectTypeList<SkillObject>()
                .Where(skill => skill != null && skill.Name != null)
                .GroupBy(skill =>
                    skill.Attributes?.FirstOrDefault()?.Name?.ToString() ??
                    "Прочие навыки");

            foreach (var group in groups)
            {
                bool first = true;

                foreach (SkillObject skill in group)
                {
                    SkillRows.Add(new ClanSkillRowVM(
                        first ? group.Key : "",
                        skill.Name.ToString(),
                        hero.GetSkillValue(skill)));

                    first = false;
                }
            }
        }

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
            RefreshProtection();

            OnPropertyChanged(nameof(CanDevelopSelectedHero));
            OnPropertyChanged(nameof(ShowSkills));
            RefreshSkillRows();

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

            CampaignTime previousBirthday =
                hero == null ? CampaignTime.Now : hero.BirthDay;

            ClanHeroAction.SetAge(hero, _companions, age);

            if (hero != null && hero.BirthDay != previousBirthday)
                ClanAgeProtection.RecaptureAge(hero);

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

    public sealed class ClanProtectionRowVM : ViewModel
    {
        public ClanProtectionRowVM(
            string name,
            bool noAging,
            bool noDeath)
        {
            Name = name;
            ProtectionText = noAging && noDeath
                ? "Оба чита"
                : noAging ? "Без старения" : "Без смерти от старости";
        }

        [DataSourceProperty]
        public string Name { get; }

        [DataSourceProperty]
        public string ProtectionText { get; }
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