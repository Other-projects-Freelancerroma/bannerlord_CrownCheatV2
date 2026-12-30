using System;
using CrownCheatV2.Settings;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    public abstract class ItemVM : ViewModel
    {
        protected string _name;

        private string _favoriteKey;
        private Action<ItemVM> _onUnfavorite;
        private Action<ItemVM> _onMoveFavorite;
        internal string FavoriteKey => _favoriteKey;

        internal bool IsSectionHeader { get; set; }
        private bool _isRowVisible = true;
        private bool _isCollapsed;
        private Action<bool> _onCollapse;

        [DataSourceProperty]
        public bool IsRowVisible => _isRowVisible;

        [DataSourceProperty]
        public bool CanCollapse => _onCollapse != null;

        [DataSourceProperty]
        public string CollapseText => _isCollapsed ? "+" : "−";

        // Состояния используются только для игровых иконок раздела.
        [DataSourceProperty]
        public bool IsSectionCollapsed => _isCollapsed;

        [DataSourceProperty]
        public bool IsSectionExpanded => !_isCollapsed;

        internal void SetRowVisible(bool visible)
        {
            if (_isRowVisible == visible)
                return;
            _isRowVisible = visible;
            OnPropertyChanged(nameof(IsRowVisible));
        }

        internal void BindCollapse(bool collapsed, Action<bool> onCollapse)
        {
            _isCollapsed = collapsed;
            _onCollapse = onCollapse;
        }

        public void ExecuteToggleCollapse()
        {
            SetCollapsed(!_isCollapsed);
        }

        internal void SetCollapsed(bool collapsed)
        {
            if (_onCollapse == null || _isCollapsed == collapsed)
                return;

            _isCollapsed = collapsed;
            OnPropertyChanged(nameof(CollapseText));
            OnPropertyChanged(nameof(IsSectionCollapsed));
            OnPropertyChanged(nameof(IsSectionExpanded));
            _onCollapse(_isCollapsed);
        }

        internal bool HasFavoriteKey => _favoriteKey != null;

        [DataSourceProperty]
        public bool CanFavorite => HasFavoriteKey;

        // Вид звёздочки определяется сохранённым состоянием, а не
        // собственным переключателем ButtonWidget.
        [DataSourceProperty]
        public bool IsFavoriteSelected
        {
            get => HasFavoriteKey && FavoritesStorage.Contains(_favoriteKey);
            set { } // Единственная команда записи — ExecuteToggleFavorite.
        }

        [DataSourceProperty]
        public string FavoriteText =>
            FavoritesStorage.Contains(_favoriteKey) ? "★" : "☆";

        internal void BindFavorite(string key, Action<ItemVM> onUnfavorite,
            Action<ItemVM> onMoveFavorite = null)
        {
            _favoriteKey = key;
            _onUnfavorite = onUnfavorite;
            _onMoveFavorite = onMoveFavorite;
        }

        [DataSourceProperty]
        public bool CanMoveFavorite => _onMoveFavorite != null &&
            FavoritesStorage.Contains(_favoriteKey);

        public void ExecuteMoveFavorite()
        {
            if (CanMoveFavorite)
                _onMoveFavorite(this);
        }

        public void ExecuteBeginMoveFavoriteHint()
        {
            if (!CanMoveFavorite) return;
            string id = FavoritesStorage.GetCollectionId(_favoriteKey);
            string name = "Все";
            foreach (var group in FavoritesStorage.GetCollections())
                if (group.Id == id) { name = group.Name; break; }
            InformationManager.ShowTooltip(typeof(string),
                "Перенести в коллекцию. Сейчас: " + name);
        }

        public void ExecuteEndMoveFavoriteHint() => InformationManager.HideTooltip();

        public void ExecuteToggleFavorite()
        {
            if (!HasFavoriteKey)
                return;

            bool changed = FavoritesStorage.TryToggle(_favoriteKey);
            OnPropertyChanged(nameof(IsFavoriteSelected));
            if (!changed)
                return;

            OnPropertyChanged(nameof(FavoriteText));
            OnPropertyChanged(nameof(CanMoveFavorite));

            if (!FavoritesStorage.Contains(_favoriteKey))
                _onUnfavorite?.Invoke(this);
        }


        // ==========================================
        // ОСНОВНЫЕ СВОЙСТВА
        // ==========================================

        [DataSourceProperty]
        public string Name
        {
            get => _name;

            set
            {
                if (_name != value)
                {
                    _name = value;

                    OnPropertyChanged(
                        nameof(Name));
                }
            }
        }

        [DataSourceProperty]
        public virtual bool IsEnabled => true;

        // ==========================================
        // УНИВЕРСАЛЬНЫЕ ЭЛЕМЕНТЫ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsHeader => false;

        // Отдельное визуальное оформление названий вкладок в избранном.
        [DataSourceProperty]
        public bool IsFavoriteGroupHeader { get; internal set; }

        [DataSourceProperty]
        public bool IsRegularHeader => IsHeader && !IsFavoriteGroupHeader;

        [DataSourceProperty]
        public virtual bool IsToggle => false;

        [DataSourceProperty]
        public virtual bool IsSlider => false;

        [DataSourceProperty]
        public virtual bool IsInput => false;

        [DataSourceProperty]
        public virtual bool IsActionButton => false;

        // ==========================================
        // ПЕРСОНАЖ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsAgeManager => false;

        [DataSourceProperty]
        public virtual bool IsSkillAdder => false;

        [DataSourceProperty]
        public virtual bool IsSkillAction => false;

        [DataSourceProperty]
        public virtual bool IsSkillLearning => false;

        // ==========================================
        // ОТРЯД
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsPersonalGarrison => false;

        [DataSourceProperty]
        public virtual bool IsPersonalPrisonerStorage => false;

        [DataSourceProperty]
        public virtual bool IsTroopRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsWandererRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsWandererRefresh => false;

        // ==========================================
        // КЛАН
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsCompanionAgeManager => false;

        [DataSourceProperty]
        public virtual bool IsClanPrisonerRelease => false;

        [DataSourceProperty]
        public virtual string SelectorLabel =>
            "Член клана";

        // ==========================================
        // КОРОЛЕВСТВО
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsSettlementTransfer => false;

        [DataSourceProperty]
        public virtual bool IsKingdomDiplomacy => false;

        [DataSourceProperty]
        public virtual bool IsDailyInfluenceInput => false;

        // ==========================================
        // ОКРУЖЕНИЕ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsCrimeManager => false;

        [DataSourceProperty]
        public virtual bool IsLordRelationManager => false;

        [DataSourceProperty]
        public virtual bool IsNotableRelationManager => false;

        [DataSourceProperty]
        public virtual bool IsCharacterDeathManager => false;

        // ==========================================
        // ФЛОТ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsShipRecruiter => false;

        [DataSourceProperty]
        public virtual bool IsPersonalShipReserve => false;

        // ==========================================
        // ПРЕДМЕТЫ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsPersonalStash => false;

        [DataSourceProperty]
        public virtual bool IsPersonalTreasury => false;

        [DataSourceProperty]
        public virtual bool IsDailyGoldBlock => false;

        [DataSourceProperty]
        public virtual bool IsItemCatalog => false;

        // ==========================================
        // НАСТРОЙКИ
        // ==========================================

        [DataSourceProperty]
        public virtual bool IsSettingsManager => false;

        [DataSourceProperty]
        public virtual bool IsProfileManager => false;

        // ==========================================
        // ВСПЛЫВАЮЩИЕ ПОДСКАЗКИ
        // ==========================================

        public virtual void ExecuteBeginHint()
        {
        }

        public virtual void ExecuteEndHint()
        {
        }
    }
}