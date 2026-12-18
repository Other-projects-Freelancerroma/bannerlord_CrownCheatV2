using System;

using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public sealed class TroopRecruiterVM : ItemVM
    {
        private int _selectedCategoryIndex = -1;
        private int _selectedCultureIndex = -1;

        private bool _refreshingOrigins;

        private string _countText =
            TroopRecruitAction.DefaultCount.ToString();

        public TroopRecruiterVM()
        {
            CategoryOptions =
                new MBBindingList<RecruitCategoryVM>();

            CultureOptions =
                new MBBindingList<RecruitCultureVM>();

            try
            {
                foreach (RecruitCategory category
                         in TroopRecruitAction.GetCategories())
                {
                    CategoryOptions.Add(
                        new RecruitCategoryVM(category));
                }

                if (CategoryOptions.Count > 0)
                {
                    SelectedCategoryIndex = 0;
                }
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to build troop recruitment catalog.",
                    exception);
            }
        }

        // ==========================================
        // ЭЛЕМЕНТЫ ИНТЕРФЕЙСА
        // ==========================================

        [DataSourceProperty]
        public override bool IsTroopRecruiter => true;

        [DataSourceProperty]
        public MBBindingList<RecruitCategoryVM>
            CategoryOptions
        { get; }

        [DataSourceProperty]
        public MBBindingList<RecruitCultureVM>
            CultureOptions
        { get; }

        [DataSourceProperty]
        public float CategoryDropdownHeight =>
            DropdownLayout.GetHeight(
                CategoryOptions.Count);

        [DataSourceProperty]
        public float CultureDropdownHeight =>
            DropdownLayout.GetHeight(
                CultureOptions.Count);

        // ==========================================
        // КАТЕГОРИЯ
        // ==========================================

        [DataSourceProperty]
        public int SelectedCategoryIndex
        {
            get => _selectedCategoryIndex;

            set
            {
                if (value < 0 ||
                    value >= CategoryOptions.Count ||
                    value == _selectedCategoryIndex)
                {
                    return;
                }

                _selectedCategoryIndex = value;

                RefreshOrigins();

                OnPropertyChanged(
                    nameof(SelectedCategoryIndex));

                OnPropertyChanged(
                    nameof(SelectedCategoryName));

                OnPropertyChanged(
                    nameof(OriginLabel));
            }
        }

        [DataSourceProperty]
        public string SelectedCategoryName =>
            _selectedCategoryIndex >= 0 &&
            _selectedCategoryIndex < CategoryOptions.Count
                ? CategoryOptions[
                    _selectedCategoryIndex].Name
                : "Нет категорий";

        // ==========================================
        // ПРИНАДЛЕЖНОСТЬ
        // ==========================================

        [DataSourceProperty]
        public string OriginLabel
        {
            get
            {
                if (_selectedCategoryIndex < 0 ||
                    _selectedCategoryIndex >=
                        CategoryOptions.Count)
                {
                    return "Принадлежность";
                }

                return CategoryOptions[
                        _selectedCategoryIndex]
                    .Category.OriginLabel;
            }
        }

        [DataSourceProperty]
        public bool CanSelectOrigin =>
            CultureOptions.Count > 1;

        [DataSourceProperty]
        public int SelectedCultureIndex
        {
            get => _selectedCultureIndex;

            set
            {
                if (_refreshingOrigins ||
                    value < 0 ||
                    value >= CultureOptions.Count ||
                    value == _selectedCultureIndex)
                {
                    return;
                }

                _selectedCultureIndex = value;

                OnPropertyChanged(
                    nameof(SelectedCultureIndex));

                OnPropertyChanged(
                    nameof(SelectedCultureName));
            }
        }

        [DataSourceProperty]
        public string SelectedCultureName =>
            _selectedCultureIndex >= 0 &&
            _selectedCultureIndex < CultureOptions.Count
                ? CultureOptions[
                    _selectedCultureIndex].Name
                : "Нет вариантов";

        // ==========================================
        // КОЛИЧЕСТВО
        // ==========================================

        [DataSourceProperty]
        public string CountText
        {
            get => _countText;

            set
            {
                if (_countText == value)
                    return;

                _countText = value;

                OnPropertyChanged(
                    nameof(CountText));
            }
        }

        // ==========================================
        // ОБНОВЛЕНИЕ ПРИНАДЛЕЖНОСТИ
        // ==========================================

        private void RefreshOrigins()
        {
            _refreshingOrigins = true;

            try
            {
                _selectedCultureIndex = -1;

                OnPropertyChanged(
                    nameof(SelectedCultureIndex));

                CultureOptions.Clear();

                if (_selectedCategoryIndex >= 0 &&
                    _selectedCategoryIndex <
                        CategoryOptions.Count)
                {
                    RecruitCategory category =
                        CategoryOptions[
                            _selectedCategoryIndex]
                        .Category;

                    foreach (RecruitOrigin origin
                             in category.Origins)
                    {
                        CultureOptions.Add(
                            new RecruitCultureVM(origin));
                    }
                }

                _selectedCultureIndex =
                    CultureOptions.Count > 0
                        ? 0
                        : -1;

                // Для обычных войск по умолчанию
                // выбираем культуру главного героя.

                if (_selectedCategoryIndex >= 0 &&
                    _selectedCategoryIndex <
                        CategoryOptions.Count &&
                    CategoryOptions[
                        _selectedCategoryIndex]
                        .Category.Name ==
                            "Войска государств")
                {
                    CultureObject preferred =
                        Hero.MainHero?.Culture;

                    if (preferred != null)
                    {
                        for (int i = 0;
                             i < CultureOptions.Count;
                             i++)
                        {
                            if (CultureOptions[i].Culture
                                == preferred)
                            {
                                _selectedCultureIndex = i;
                                break;
                            }
                        }
                    }
                }
            }
            finally
            {
                _refreshingOrigins = false;
            }

            OnPropertyChanged(
                nameof(SelectedCultureIndex));

            OnPropertyChanged(
                nameof(SelectedCultureName));

            OnPropertyChanged(
                nameof(CultureDropdownHeight));

            OnPropertyChanged(
                nameof(CanSelectOrigin));
        }

        // ==========================================
        // ОТКРЫТИЕ КАТАЛОГА ВОЙСК
        // ==========================================

        public void ExecuteOpenTroopCatalog()
        {
            if (_selectedCultureIndex < 0 ||
                _selectedCultureIndex >=
                    CultureOptions.Count)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Выберите категорию войск."));

                return;
            }

            if (!int.TryParse(
                    CountText,
                    out int count) ||
                count < 1 ||
                count > TroopRecruitAction.MaxCount)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        "Введите количество от 1 до "
                        + TroopRecruitAction.MaxCount
                        + "."));

                return;
            }

            RecruitOrigin origin =
                CultureOptions[
                    _selectedCultureIndex].Origin;

            TroopRecruitAction.Open(
                origin.Troops,
                count);
        }
    }

    // ==========================================
    // ПУНКТ КАТЕГОРИИ
    // ==========================================

    public sealed class RecruitCategoryVM : ViewModel
    {
        internal RecruitCategory Category { get; }

        internal RecruitCategoryVM(
            RecruitCategory category)
        {
            Category = category;
        }

        [DataSourceProperty]
        public string Name =>
            Category.Name;
    }

    // ==========================================
    // ПУНКТ ПРИНАДЛЕЖНОСТИ
    // ==========================================

    public sealed class RecruitCultureVM : ViewModel
    {
        internal RecruitOrigin Origin { get; }

        public CultureObject Culture =>
            Origin.Culture;

        internal RecruitCultureVM(
            RecruitOrigin origin)
        {
            Origin = origin;
        }

        [DataSourceProperty]
        public string Name =>
            Origin.Name;
    }
}