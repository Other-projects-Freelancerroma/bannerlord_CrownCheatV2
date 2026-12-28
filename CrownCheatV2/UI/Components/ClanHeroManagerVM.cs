using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;
using CrownCheatV2.Logic.Behaviors;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class ClanHeroManagerVM : ItemVM
    {
        private const int AllHeroes = 0;
        private const int Family = 1;
        private const int Companions = 2;

        private int _categoryIndex;
        private int _selectedCompanionIndex = -1;
        private bool _refreshing;

        private string _targetAgeText = "";
        private string _relationInputText = "10";

        private readonly ClanSkillHintVM _skillHint;

        public ClanHeroManagerVM()
        {
            CategoryOptions = new MBBindingList<DropdownOptionVM>();
            CategoryOptions.Add(new DropdownOptionVM("Все персонажи"));
            CategoryOptions.Add(new DropdownOptionVM("Члены семьи"));
            CategoryOptions.Add(new DropdownOptionVM("Спутники"));

            CompanionOptions = new MBBindingList<ClanHeroOptionVM>();
            ActiveClanProtection = new MBBindingList<ClanProtectionRowVM>();
            DevelopmentItems = new MBBindingList<ItemVM>();

            _skillHint = new ClanSkillHintVM(() => SelectedHero);

            DevelopmentItems.Add(new CharacterPointsVM(
                "Очки атрибутов", amount =>
                    CharacterPointsAction.AddAttributePoints(SelectedHero, amount)));

            DevelopmentItems.Add(new CharacterPointsVM(
                "Очки фокуса", amount =>
                    CharacterPointsAction.AddFocusPoints(SelectedHero, amount)));

            DevelopmentItems.Add(_skillHint);

            DevelopmentItems.Add(new ClanSkillLevelVM(
                () => SelectedHero, _skillHint.ExecuteEndHint));

            DevelopmentItems.Add(new SkillExperienceVM(
                () => CanDevelopSelectedHero ? SelectedHero : null,
                _skillHint.ExecuteEndHint));

            DevelopmentItems.Add(new SkillPerkResetVM(() => SelectedHero));
            DevelopmentItems.Add(new PairedPerksVM(() => SelectedHero));

            RefreshHeroes();
        }

        [DataSourceProperty]
        public override bool IsCompanionAgeManager => true;

        [DataSourceProperty]
        public override string SelectorLabel => "Персонаж";

        [DataSourceProperty]
        public MBBindingList<DropdownOptionVM> CategoryOptions { get; }

        [DataSourceProperty]
        public int CategoryIndex
        {
            get => _categoryIndex;
            set
            {
                if (_refreshing || value < AllHeroes ||
                    value > Companions || value == _categoryIndex)
                    return;

                _skillHint.ExecuteEndHint();
                _categoryIndex = value;

                OnPropertyChanged(nameof(CategoryIndex));
                OnPropertyChanged(nameof(CategoryName));

                RefreshHeroes();
            }
        }

        [DataSourceProperty]
        public string CategoryName => CategoryOptions[_categoryIndex].Name;

        [DataSourceProperty]
        public float CategoryDropdownHeight =>
            DropdownLayout.GetHeight(CategoryOptions.Count);

        private IEnumerable<Hero> GetCategoryHeroes()
        {
            switch (_categoryIndex)
            {
                case Family:
                    return ClanHeroAction.GetHeroes(false);

                case Companions:
                    return ClanHeroAction.GetHeroes(true);

                default:
                    return ClanHeroAction.GetHeroes(false)
                        .Concat(ClanHeroAction.GetHeroes(true))
                        .Distinct()
                        .OrderBy(hero => hero.Name.ToString())
                        .ThenBy(hero => hero.StringId);
            }
        }

        private static bool IsCompanion(Hero hero)
        {
            return ClanHeroAction.IsEligible(hero, true);
        }

        private static bool IsEligible(Hero hero)
        {
            return ClanHeroAction.IsEligible(hero, true) ||
                   ClanHeroAction.IsEligible(hero, false);
        }

        [DataSourceProperty]
        public MBBindingList<ClanHeroOptionVM> CompanionOptions { get; }

        [DataSourceProperty]
        public float ClanHeroDropdownHeight =>
            DropdownLayout.GetHeight(CompanionOptions.Count);

        private Hero SelectedHero =>
            _selectedCompanionIndex >= 0 &&
            _selectedCompanionIndex < CompanionOptions.Count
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
                if (_refreshing || value < 0 ||
                    value >= CompanionOptions.Count ||
                    value == _selectedCompanionIndex)
                    return;

                _skillHint.ExecuteEndHint();
                _selectedCompanionIndex = value;

                RefreshSelection();
            }
        }

        [DataSourceProperty]
        public string SelectedCompanionName =>
            SelectedHero?.Name.ToString() ?? "Нет персонажей";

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
                : "(Текущие: " +
                    (int)SelectedHero.GetRelationWithPlayer() + ")";

        [DataSourceProperty]
        public bool CanChangeClanAgeProtection =>
            IsEligible(SelectedHero) &&
            ClanAgeProtection.IsAvailable &&
            GameStateManager.Current?.ActiveState is MapState;

        [DataSourceProperty]
        public bool CanChangeClanOldAgeProtection =>
            CanChangeClanAgeProtection &&
            PatchManager.IsPlayerIllnessAvailable;

        [DataSourceProperty]
        public bool CanResetClanProtection =>
            ClanAgeProtection.IsAvailable &&
            ActiveClanProtection.Count > 0 &&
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
                : "Активная защита: " + ActiveClanProtection.Count;

        private void RefreshProtection()
        {
            bool oldRefreshing = _refreshing;
            _refreshing = true;

            try
            {
                ActiveClanProtection.Clear();

                foreach (Hero hero in GetCategoryHeroes())
                {
                    bool noAging = ClanAgeProtection.IsNoAging(hero);
                    bool noDeath = ClanAgeProtection.IsNoOldAgeDeath(hero);

                    if (noAging || noDeath)
                    {
                        string category = IsCompanion(hero)
                            ? " (спутник)"
                            : " (семья)";

                        ActiveClanProtection.Add(new ClanProtectionRowVM(
                            hero.Name.ToString() + category,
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

            bool saved;

            if (_categoryIndex == AllHeroes)
                saved = ClanAgeProtection.ResetAll();
            else
                saved = ClanAgeProtection.ResetGroup(
                    _categoryIndex == Companions);

            if (!saved)
                ShowProtectionSaveWarning();

            RefreshProtection();
            RefreshHeroValues();
        }

        private static void ShowProtectionSaveWarning()
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "Не удалось сохранить индивидуальные настройки. " +
                "Проверьте журнал мода."));
        }

        [DataSourceProperty]
        public MBBindingList<ItemVM> DevelopmentItems { get; }

        [DataSourceProperty]
        public bool CanDevelopSelectedHero =>
            IsEligible(SelectedHero) &&
            HeroDevelopmentAction.CanDevelop(SelectedHero);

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

                foreach (Hero hero in GetCategoryHeroes())
                {
                    CompanionOptions.Add(new ClanHeroOptionVM(hero));

                    if (hero == previous)
                        _selectedCompanionIndex = CompanionOptions.Count - 1;
                }

                if (_selectedCompanionIndex < 0 && CompanionOptions.Count > 0)
                    _selectedCompanionIndex = 0;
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
                InformationManager.DisplayMessage(new InformationMessage(
                    "Введите целый возраст от 20 до 100."));
                return;
            }

            Hero hero = SelectedHero;

            CampaignTime previousBirthday =
                hero == null ? CampaignTime.Now : hero.BirthDay;

            ClanHeroAction.SetAge(hero, IsCompanion(hero), age);

            if (hero != null && hero.BirthDay != previousBirthday)
                ClanAgeProtection.RecaptureAge(hero);

            if (!IsEligible(hero))
                RefreshHeroes();
            else
                RefreshHeroValues();
        }

        public void ExecuteApplyRelation()
        {
            if (!int.TryParse(RelationInputText, out int amount))
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    "Введите целое число, например 20 или -15."));
                return;
            }

            Hero hero = SelectedHero;

            ClanHeroAction.ChangeRelation(
                hero, IsCompanion(hero), amount);

            if (!IsEligible(hero))
                RefreshHeroes();
            else
                RefreshHeroValues();
        }
    }

    public sealed class ClanSkillHintVM : ItemVM
    {
        private readonly Func<Hero> _getHero;
        private readonly BasicTooltipViewModel _tooltip;
        private bool _visible;

        internal ClanSkillHintVM(Func<Hero> getHero)
        {
            _name = "Все навыки выбранного персонажа";
            _getHero = getHero;

            _tooltip = new BasicTooltipViewModel(() =>
            {
                Hero hero = _getHero();

                if (hero == null)
                    return new List<TooltipProperty>();

                return CampaignUIHelper.GetInventoryCharacterTooltip(hero);
            });
        }

        [DataSourceProperty]
        public override bool IsHeader => true;

        public override void ExecuteBeginHint()
        {
            Hero hero = _getHero();

            if (hero == null || !HeroDevelopmentAction.CanDevelop(hero))
                return;

            _tooltip.ExecuteBeginHint();
            _visible = true;
        }

        public override void ExecuteEndHint()
        {
            if (!_visible)
                return;

            _visible = false;
            _tooltip.ExecuteEndHint();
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
