using System;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;

using CrownCheatV2.Core;
using CrownCheatV2.UI.Components;
using CrownCheatV2.UI.Tabs;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public class CrownCheatViewModel : ViewModel
    {
        private static CheatTabId _lastSelectedTabId =
            CheatTabId.Player;

        private readonly Campaign _campaign;

        private TabVM _selectedTab;

        // Состояние разделов не записывается в сохранения игры.
        private static readonly HashSet<string> CollapsedSections =
            new HashSet<string>(StringComparer.Ordinal);
        private static string _lastSearchQuery = "";
        private static bool _lastOnlyActive;
        private bool _onlyActiveCheats = _lastOnlyActive;
        private string _searchText = _lastSearchQuery;
        private string _appliedSearchText = _lastSearchQuery;
        private bool _resetSearchScroll;

        private const int CollectionsPerPage = 3;
        private static string _lastCollectionId;
        private string _collectionId = _lastCollectionId;
        private int _collectionOffset;
        private int _collectionCount;
        private bool _updatingCollectionSlots;
        private bool _resetFavoritesScroll;
        private string _collectionName = "";
        private string _movingFavoriteKey;
        private enum CollectionOperation { None, Create, Rename, Delete }
        private CollectionOperation _collectionOperation;

        private readonly Dictionary<CheatTabId, int> _tabCounts =
            new Dictionary<CheatTabId, int>();
        private bool _countRefreshFailed;

        private readonly List<MBBindingList<ItemVM>> _activeLists =
            new List<MBBindingList<ItemVM>>();

        public CrownCheatViewModel()
        {
            _campaign = Campaign.Current;
            Notes = new NotesTabVM(_campaign);

            Tabs = new MBBindingList<TabVM>();

            AddTab(CheatTabId.Favorites, "Избранное");
            AddTab(CheatTabId.Search, "Поиск");
            AddTab(CheatTabId.Player, "Персонаж");
            AddTab(CheatTabId.Party, "Отряд");
            AddTab(CheatTabId.Clan, "Клан");
            AddTab(CheatTabId.Kingdom, "Королевство");
            AddTab(CheatTabId.World, "Окружение");
            AddTab(CheatTabId.Battle, "Битва");
            AddTab(CheatTabId.Naval, "Флот");
            AddTab(CheatTabId.Smithing, "Кузница");
            AddTab(CheatTabId.Catalog, "Предметы");
            AddTab(CheatTabId.Notes, "Заметки");
            AddTab(CheatTabId.Settings, "Настройки");

            if (Tabs.Count > 0)
            {
                TabVM initialTab = Tabs[0];

                foreach (TabVM tab in Tabs)
                {
                    if (tab.Id == _lastSelectedTabId)
                    {
                        initialTab = tab;
                        break;
                    }
                }

                SelectTab(initialTab);
            }
        }

        [DataSourceProperty]
        public MBBindingList<TabVM> Tabs { get; }

        // ==========================================
        // ОТДЕЛЬНЫЕ СПИСКИ ДЛЯ ШАБЛОНОВ ВКЛАДОК
        // ==========================================

        [DataSourceProperty]
        public MBBindingList<ItemVM> PlayerItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> PartyItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> ClanItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> KingdomItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> WorldItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> BattleItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> NavalItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> SmithingItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> CatalogItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public MBBindingList<ItemVM> SettingsItems { get; } =
            new MBBindingList<ItemVM>();

        [DataSourceProperty]
        public NotesTabVM Notes { get; }

        [DataSourceProperty]
        public bool IsNotesSelected => _selectedTab?.Id == CheatTabId.Notes;

        [DataSourceProperty]
        public bool IsCheatContentVisible => !IsNotesSelected;

        [DataSourceProperty]
        public bool IsSearchSelected => _selectedTab?.Id == CheatTabId.Search;

        [DataSourceProperty]
        public float ContentTopMargin => IsSearchSelected ? 100f :
            IsFavoritesSelected ? FavoriteCollectionToolbarHeight : ShowSectionTools ? 44f : 0f;

        [DataSourceProperty]
        public bool IsFavoritesSelected => _selectedTab?.Id == CheatTabId.Favorites;

        [DataSourceProperty]
        public bool ShowRegularSectionTools => !IsFavoritesSelected && ShowSectionTools;

        // Четыре постоянные кнопки, каждая с собственной командой.
        // Прокрутка изменяет данные слотов, а не создаёт новые ItemTemplate.
        private readonly FavoritesStorage.Collection[] _collectionSlots =
            new FavoritesStorage.Collection[CollectionsPerPage];

        [DataSourceProperty]
        public bool CanSelectCollection => _collectionOperation == CollectionOperation.None;

        [DataSourceProperty]
        public bool FavoriteAllSelected
        {
            get => _movingFavoriteKey == null && _collectionId == null;
            set { } // Выбор меняется исключительно через Command.Click.
        }

        public void ExecuteSelectFavoriteAll() => SelectFavoriteCollection(null);

        private string CollectionSlotName(int index)
        {
            string name = _collectionSlots[index]?.Name ?? "";
            return name.Length > 14 ? name.Substring(0, 13) + "…" : name;
        }

        private bool CollectionSlotSelected(int index) =>
            _movingFavoriteKey == null &&
            _collectionSlots[index] != null &&
            _collectionSlots[index].Id == _collectionId;

        private void SelectCollectionSlot(int index)
        {
            var group = _collectionSlots[index];
            if (group != null)
                SelectFavoriteCollection(group.Id);
        }

        [DataSourceProperty]
        public bool HasFavoriteCollection1 => _collectionSlots[0] != null;
        [DataSourceProperty]
        public bool HasFavoriteCollection2 => _collectionSlots[1] != null;
        [DataSourceProperty]
        public bool HasFavoriteCollection3 => _collectionSlots[2] != null;

        [DataSourceProperty]
        public string FavoriteCollection1Name => CollectionSlotName(0);
        [DataSourceProperty]
        public string FavoriteCollection2Name => CollectionSlotName(1);
        [DataSourceProperty]
        public string FavoriteCollection3Name => CollectionSlotName(2);

        [DataSourceProperty]
        public bool FavoriteCollection1Selected { get => CollectionSlotSelected(0); set { } }
        [DataSourceProperty]
        public bool FavoriteCollection2Selected { get => CollectionSlotSelected(1); set { } }
        [DataSourceProperty]
        public bool FavoriteCollection3Selected { get => CollectionSlotSelected(2); set { } }

        public void ExecuteSelectFavoriteCollection1() => SelectCollectionSlot(0);
        public void ExecuteSelectFavoriteCollection2() => SelectCollectionSlot(1);
        public void ExecuteSelectFavoriteCollection3() => SelectCollectionSlot(2);

        private void NotifyCollectionSelection()
        {
            OnPropertyChanged(nameof(FavoriteAllSelected));
            OnPropertyChanged(nameof(FavoriteCollection1Selected));
            OnPropertyChanged(nameof(FavoriteCollection2Selected));
            OnPropertyChanged(nameof(FavoriteCollection3Selected));
        }

        private int MaxCollectionOffset => Math.Max(0, _collectionCount - CollectionsPerPage);

        [DataSourceProperty]
        public bool CanScrollFavoriteCollections => MaxCollectionOffset > 0;

        [DataSourceProperty]
        public float FavoriteCollectionToolbarHeight => CanScrollFavoriteCollections ? 116f : 98f;

        [DataSourceProperty]
        public float FavoriteCollectionWheelHeight => CanScrollFavoriteCollections ? 62f : 44f;

        [DataSourceProperty]
        public float FavoriteCollectionActionTop => CanScrollFavoriteCollections ? 66f : 49f;

        // ScrollbarWidget использует float. При этом позиция всегда целая
        // и соответствует индексу первой видимой пользовательской коллекции.
        [DataSourceProperty]
        public float FavoriteCollectionScrollMax => Math.Max(1, MaxCollectionOffset);

        [DataSourceProperty]
        public float FavoriteCollectionThumbWidth => Math.Max(28f,
            Math.Min(533f, 533f * CollectionsPerPage / Math.Max(CollectionsPerPage, _collectionCount)));

        [DataSourceProperty]
        public float FavoriteCollectionScrollPosition
        {
            get => _collectionOffset;
            set
            {
                if (_updatingCollectionSlots || !IsFavoritesSelected || !CanSelectCollection ||
                    float.IsNaN(value) || float.IsInfinity(value))
                    return;

                int offset = (int)Math.Round(Math.Max(0f,
                    Math.Min((float)MaxCollectionOffset, value)));

                SetFavoriteCollectionOffset(offset);
            }
        }

        internal void ScrollFavoriteCollections(int direction)
        {
            if (!IsFavoritesSelected || !CanSelectCollection ||
                !CanScrollFavoriteCollections || direction == 0)
                return;

            SetFavoriteCollectionOffset(_collectionOffset + (direction > 0 ? 1 : -1));
        }

        private void SetFavoriteCollectionOffset(int offset)
        {
            offset = Math.Max(0, Math.Min(MaxCollectionOffset, offset));
            if (offset == _collectionOffset) return;

            _collectionOffset = offset;
            // Не меняем выбранную коллекцию, не пересоздаём список читов,
            // не сохраняем настройки: обновляются только три имени кнопок.
            RefreshCollectionTabs(false, false);
        }

        [DataSourceProperty]
        public bool ShowCollectionActions => _collectionOperation == CollectionOperation.None &&
            _movingFavoriteKey == null;
        [DataSourceProperty]
        public bool ShowFavoriteSectionTools => ShowCollectionActions && ShowSectionTools;
        [DataSourceProperty]
        public bool ShowCustomCollectionActions => ShowCollectionActions && _collectionId != null;
        [DataSourceProperty]
        public bool ShowCollectionNameEditor => _collectionOperation == CollectionOperation.Create ||
            _collectionOperation == CollectionOperation.Rename;
        [DataSourceProperty]
        public bool ShowCollectionDelete => _collectionOperation == CollectionOperation.Delete;
        [DataSourceProperty]
        public bool ShowFavoriteMove => _movingFavoriteKey != null;
        [DataSourceProperty]
        public string CollectionNameText
        {
            get => _collectionName;
            set
            {
                value = value ?? "";
                if (_collectionName == value) return;
                _collectionName = value;
                OnPropertyChanged(nameof(CollectionNameText));
            }
        }

        [DataSourceProperty]
        public string CollectionDeleteText => "Удалить «" +
            (FavoritesStorage.GetCollections().FirstOrDefault(c => c.Id == _collectionId)?.Name ?? "") +
            "»? Читы останутся во всех.";

        private void NotifyCollectionControls()
        {
            OnPropertyChanged(nameof(ShowCollectionActions));
            OnPropertyChanged(nameof(ShowFavoriteSectionTools));
            OnPropertyChanged(nameof(ShowCustomCollectionActions));
            OnPropertyChanged(nameof(ShowCollectionNameEditor));
            OnPropertyChanged(nameof(ShowCollectionDelete));
            OnPropertyChanged(nameof(ShowFavoriteMove));
            OnPropertyChanged(nameof(CollectionDeleteText));
            OnPropertyChanged(nameof(CanSelectCollection));
            NotifyCollectionSelection();
        }

        private void RefreshCollectionTabs(bool revealSelected, bool refreshControls = true)
        {
            var groups = FavoritesStorage.GetCollections();
            if (_collectionId != null && !groups.Any(c => c.Id == _collectionId))
                _lastCollectionId = _collectionId = null;

            bool countChanged = _collectionCount != groups.Length;
            _collectionCount = groups.Length;
            _collectionOffset = Math.Max(0, Math.Min(MaxCollectionOffset, _collectionOffset));
            if (revealSelected && _collectionId != null)
            {
                int selectedIndex = Array.FindIndex(groups, c => c.Id == _collectionId);
                if (selectedIndex < _collectionOffset)
                    _collectionOffset = selectedIndex;
                else if (selectedIndex >= _collectionOffset + CollectionsPerPage)
                    _collectionOffset = selectedIndex - CollectionsPerPage + 1;
                _collectionOffset = Math.Max(0, Math.Min(MaxCollectionOffset, _collectionOffset));
            }

            _updatingCollectionSlots = true;
            try
            {
                for (int i = 0; i < CollectionsPerPage; i++)
                {
                    int index = _collectionOffset + i;
                    _collectionSlots[i] = index < groups.Length ? groups[index] : null;
                }
                OnPropertyChanged(nameof(HasFavoriteCollection1));
                OnPropertyChanged(nameof(HasFavoriteCollection2));
                OnPropertyChanged(nameof(HasFavoriteCollection3));
                OnPropertyChanged(nameof(FavoriteCollection1Name));
                OnPropertyChanged(nameof(FavoriteCollection2Name));
                OnPropertyChanged(nameof(FavoriteCollection3Name));
                if (countChanged || refreshControls)
                {
                    // Сначала диапазон и размер ручки, затем позиция.
                    OnPropertyChanged(nameof(FavoriteCollectionScrollMax));
                    OnPropertyChanged(nameof(FavoriteCollectionThumbWidth));
                    OnPropertyChanged(nameof(CanScrollFavoriteCollections));
                    OnPropertyChanged(nameof(FavoriteCollectionToolbarHeight));
                    OnPropertyChanged(nameof(FavoriteCollectionWheelHeight));
                    OnPropertyChanged(nameof(FavoriteCollectionActionTop));
                    OnPropertyChanged(nameof(ContentTopMargin));
                }
                OnPropertyChanged(nameof(FavoriteCollectionScrollPosition));
                if (refreshControls || countChanged)
                    NotifyCollectionControls();
                else
                    NotifyCollectionSelection();
            }
            finally
            {
                _updatingCollectionSlots = false;
            }
        }

        private void SelectFavoriteCollection(string id)
        {
            if (!IsFavoritesSelected || !CanSelectCollection) return;
            InformationManager.HideTooltip();
            if (_movingFavoriteKey != null)
            {
                if (!FavoritesStorage.TryMove(_movingFavoriteKey, id))
                {
                    RefreshCollectionTabs(false);
                    return;
                }
                ExecuteCancelCollectionOperation();
                // Остаёмся в исходной коллекции, чтобы удобно переносить и другие читы.
                SelectTab(_selectedTab);
                return;
            }
            if (_collectionId == id)
            {
                NotifyCollectionSelection();
                return;
            }
            _lastCollectionId = _collectionId = id;
            _resetFavoritesScroll = true;
            SelectTab(_selectedTab);
        }

        public void ExecuteCreateCollection()
        {
            if (!IsFavoritesSelected || !ShowCollectionActions) return;
            _collectionOperation = CollectionOperation.Create;
            CollectionNameText = "";
            NotifyCollectionControls();
        }

        public void ExecuteRenameCollection()
        {
            if (!IsFavoritesSelected || !ShowCustomCollectionActions) return;
            var group = FavoritesStorage.GetCollections().FirstOrDefault(c => c.Id == _collectionId);
            if (group == null) return;
            _collectionOperation = CollectionOperation.Rename;
            CollectionNameText = group.Name;
            NotifyCollectionControls();
        }

        public void ExecuteDeleteCollection()
        {
            if (!IsFavoritesSelected || !ShowCustomCollectionActions) return;
            _collectionOperation = CollectionOperation.Delete;
            NotifyCollectionControls();
        }

        public void ExecuteConfirmCollectionName()
        {
            if (!IsFavoritesSelected || !ShowCollectionNameEditor) return;
            if (_collectionOperation == CollectionOperation.Create)
            {
                if (!FavoritesStorage.TryCreate(CollectionNameText, out string id)) return;
                _lastCollectionId = _collectionId = id;
                _resetFavoritesScroll = true;
            }
            else if (!FavoritesStorage.TryRename(_collectionId, CollectionNameText))
                return;
            ExecuteCancelCollectionOperation();
            SelectTab(_selectedTab);
        }

        public void ExecuteConfirmCollectionDelete()
        {
            if (!IsFavoritesSelected || !ShowCollectionDelete) return;
            if (!FavoritesStorage.TryDelete(_collectionId)) return;
            _lastCollectionId = _collectionId = null;
            _resetFavoritesScroll = true;
            ExecuteCancelCollectionOperation();
            SelectTab(_selectedTab);
        }

        public void ExecuteCancelCollectionOperation()
        {
            _collectionOperation = CollectionOperation.None;
            _movingFavoriteKey = null;
            CollectionNameText = "";
            NotifyCollectionControls();
        }

        private void BeginMoveFavorite(ItemVM item)
        {
            if (!IsFavoritesSelected || item == null || !FavoritesStorage.Contains(item.FavoriteKey) ||
                _collectionOperation != CollectionOperation.None) return;
            InformationManager.HideTooltip();
            _movingFavoriteKey = item.FavoriteKey;
            NotifyCollectionControls();
        }

        [DataSourceProperty]
        public bool ShowSectionTools
        {
            get
            {
                if (_selectedTab == null || IsSearchSelected || IsNotesSelected)
                    return false;
                foreach (MBBindingList<ItemVM> list in _activeLists)
                    foreach (ItemVM row in list)
                        if (row.CanCollapse)
                            return true;
                return false;
            }
        }

        [DataSourceProperty]
        public bool OnlyActiveCheats
        {
            get => _onlyActiveCheats;
            set
            {
                if (_onlyActiveCheats == value)
                    return;
                _lastOnlyActive = _onlyActiveCheats = value;
                OnPropertyChanged(nameof(OnlyActiveCheats));
                if (IsSearchSelected)
                    ExecuteSearchCheats();
            }
        }

        public void ExecuteCollapseAll()
        {
            SetAllSectionsCollapsed(true);
        }

        public void ExecuteExpandAll()
        {
            SetAllSectionsCollapsed(false);
        }

        private void SetAllSectionsCollapsed(bool collapsed)
        {
            if (!ShowSectionTools)
                return;

            InformationManager.HideTooltip();
            // Сохраняем позицию и восстанавливаем её с учётом
            // нового диапазона прокрутки после перерасчёта Gauntlet.
            CrownCheatUI.CaptureMenuScroll(_selectedTab.Id);
            foreach (MBBindingList<ItemVM> list in _activeLists)
                foreach (ItemVM row in list)
                    if (row.CanCollapse)
                        row.SetCollapsed(collapsed);
            CrownCheatUI.QueueMenuScroll(_selectedTab.Id);
        }

        [DataSourceProperty]
        public string CheatSearchText
        {
            get => _searchText;
            set
            {
                string text = value ?? "";
                if (text == _searchText)
                    return;
                _searchText = text;
                OnPropertyChanged(nameof(CheatSearchText));
            }
        }

        public void ExecuteSearchCheats()
        {
            if (!IsSearchSelected)
                return;
            _lastSearchQuery = _appliedSearchText = CheatSearchText.Trim();
            _resetSearchScroll = true;
            SelectTab(_selectedTab);
        }

        public void ExecuteClearCheatSearch()
        {
            CheatSearchText = "";
            ExecuteSearchCheats();
        }

        [DataSourceProperty]
        public string TitleText => "CROWN CHEAT V2";

        [DataSourceProperty]
        public string DoneText => "Готово";

        // ==========================================
        // СОЗДАНИЕ ВКЛАДКИ
        // ==========================================

        private void AddTab(CheatTabId id, string name)
        {
            Tabs.Add(new TabVM(id, name, SelectTab));
        }

        // ==========================================
        // ЗАПОМИНАНИЕ ВЫБОРА В КАТАЛОГАХ
        // ==========================================

        internal void SaveCatalogSelections()
        {
            foreach (MBBindingList<ItemVM> items in _activeLists)
                CatalogSelectionMemory.Capture(_campaign, items);
        }

        // Избранное повторно использует исходные шаблоны вкладок.
        // В каждый список попадают только нужные элементы.
        public void SelectTab(TabVM tab)
        {
            if (tab == null)
                return;

            if (IsNotesSelected)
                Notes.Flush();

            Stopwatch timer = Stopwatch.StartNew();
            SaveCatalogSelections();
            InformationManager.HideTooltip();

            bool favorites = tab.Id == CheatTabId.Favorites;
            bool search = tab.Id == CheatTabId.Search;
            if (!favorites || !IsFavoritesSelected)
                ExecuteCancelCollectionOperation();
            if (favorites)
            {
                // Проверяем существование последней выбранной коллекции до фильтрации.
                if (_collectionId != null &&
                    !FavoritesStorage.GetCollections().Any(c => c.Id == _collectionId))
                    _lastCollectionId = _collectionId = null;
            }
            var prepared = new Dictionary<CheatTabId, MBBindingList<ItemVM>>();

            if (favorites || search)
            {
                foreach (TabVM source in Tabs)
                {
                    if (source.Id == CheatTabId.Favorites ||
                        source.Id == CheatTabId.Search ||
                        source.Id == CheatTabId.Settings ||
                        source.Id == CheatTabId.Notes ||
                        (favorites && FavoritesStorage.GetKeys(source.Id + ":", _collectionId).Length == 0) ||
                        (search && !_onlyActiveCheats && string.IsNullOrWhiteSpace(_appliedSearchText)))
                        continue;

                    var rows = new MBBindingList<ItemVM>();
                    var builder = new FavoriteItemBuilder(source.Id, rows, favorites,
                        favorites ? (Action<ItemVM>)RemoveFromFavorites : null,
                        search ? _appliedSearchText : null, source.Name,
                        search && _onlyActiveCheats, favorites ? _collectionId : null,
                        favorites && FavoritesStorage.GetCollections().Length > 0
                            ? (Action<ItemVM>)BeginMoveFavorite : null);
                    BuildTab(source.Id, builder);
                    if (favorites)
                        builder.AddMissing();

                    if (rows.Count == 0)
                        continue;

                    var group = new MBBindingList<ItemVM>();
                    group.Add(new HeaderVM(source.Name.ToUpperInvariant())
                    {
                        IsFavoriteGroupHeader = true
                    });
                    foreach (ItemVM row in rows)
                        group.Add(row);
                    prepared.Add(source.Id, group);
                }

                if (prepared.Count == 0)
                    prepared.Add(CheatTabId.Player, search
                        ? CreateEmptySearch()
                        : CreateEmptyFavorites());
            }
            else if (tab.Id == CheatTabId.Notes)
            {
                Notes.EnsureLoaded();
            }
            else
            {
                if (GetTabItems(tab.Id) == null)
                    return;

                var rows = new MBBindingList<ItemVM>();
                if (tab.Id == CheatTabId.Settings)
                    SettingsTabVM.Build(rows);
                else
                    BuildTab(tab.Id, new FavoriteItemBuilder(tab.Id, rows, false, null));

                prepared.Add(tab.Id, rows);
            }

            foreach (var group in prepared)
            {
                CatalogSelectionMemory.Restore(_campaign, group.Value);
                if (!search)
                    ConfigureSections(tab.Id, group.Key, group.Value, favorites ? _collectionId : null);
            }

            long prepareMs = timer.ElapsedMilliseconds;

            if (_selectedTab != null && !IsNotesSelected)
                CrownCheatUI.CaptureMenuScroll(_selectedTab.Id);

            foreach (MBBindingList<ItemVM> oldList in _activeLists)
                oldList.Clear();
            _activeLists.Clear();

            if (_selectedTab != null)
                _selectedTab.IsSelected = false;

            _selectedTab = tab;
            _selectedTab.IsSelected = true;
            OnPropertyChanged(nameof(IsSearchSelected));
            OnPropertyChanged(nameof(IsFavoritesSelected));
            OnPropertyChanged(nameof(IsNotesSelected));
            OnPropertyChanged(nameof(IsCheatContentVisible));

            int totalRows = 0;
            foreach (var group in prepared)
            {
                MBBindingList<ItemVM> target = GetTabItems(group.Key);
                _activeLists.Add(target);
                foreach (ItemVM row in group.Value)
                    target.Add(row);
                totalRows += target.Count;
            }

            OnPropertyChanged(nameof(ShowSectionTools));
            OnPropertyChanged(nameof(ShowRegularSectionTools));
            OnPropertyChanged(nameof(ContentTopMargin));
            if (favorites)
                RefreshCollectionTabs(true);

            _lastSelectedTabId = tab.Id;
            if (!IsNotesSelected)
                CrownCheatUI.QueueMenuScroll(tab.Id, (search && _resetSearchScroll) ||
                    (favorites && _resetFavoritesScroll));
            _resetFavoritesScroll = false;
            _resetSearchScroll = false;
            RefreshTabCounts();
            long totalMs = timer.ElapsedMilliseconds;
            CheatLogger.Info(
                $"UI: tab={tab.Id}; rows={totalRows}; " +
                $"prepare={prepareMs} ms; " +
                $"publish={totalMs - prepareMs} ms; total={totalMs} ms.");
        }

        internal CheatTabId SelectedTabId => _selectedTab?.Id ?? CheatTabId.Player;

        // Счётчики учитывают именно настройки, а не количество
        // отображаемых строк, поэтому избранное не дублирует читы.
        internal void RefreshTabCounts()
        {
            try
            {
                _tabCounts.Clear();
                foreach (CheatDefinition definition in CheatRegistry.All)
                {
                    if (!definition.IsActive())
                        continue;

                    _tabCounts.TryGetValue(definition.Tab, out int current);
                    _tabCounts[definition.Tab] = current + 1;
                }

                _tabCounts.TryGetValue(CheatTabId.Clan, out int clanCount);
                _tabCounts[CheatTabId.Clan] = clanCount + ClanAgeProtection.ActiveCount;

                foreach (TabVM tab in Tabs)
                {
                    _tabCounts.TryGetValue(tab.Id, out int activeCount);
                    tab.SetActiveCount(activeCount);
                }

                _countRefreshFailed = false;
            }
            catch (Exception ex)
            {
                if (!_countRefreshFailed)
                    CheatLogger.Error("Не удалось обновить счётчики вкладок.", ex);
                _countRefreshFailed = true;
            }
        }

        private MBBindingList<ItemVM> CreateEmptySearch()
        {
            var rows = new MBBindingList<ItemVM>();
            string message = _onlyActiveCheats
                ? (string.IsNullOrWhiteSpace(_appliedSearchText)
                    ? "Активные читы не найдены"
                    : "По запросу нет активных читов")
                : (string.IsNullOrWhiteSpace(_appliedSearchText)
                    ? "Введите название чита и нажмите «Найти»"
                    : "Ничего не найдено");
            rows.Add(new HeaderVM(message));
            return rows;
        }

        // Настройки разделов независимы для обычной вкладки и избранного.
        // В поиске все результаты открыты независимо от свёрнутых секций.
        private static void ConfigureSections(CheatTabId scope, CheatTabId source,
            MBBindingList<ItemVM> rows, string collectionId = null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                ItemVM header = rows[i];
                bool isSection = header.IsSectionHeader ||
                    (source == CheatTabId.Settings && header.IsHeader);
                if (!isSection)
                    continue;

                var children = new List<ItemVM>();
                for (int j = i + 1; j < rows.Count; j++)
                {
                    ItemVM row = rows[j];
                    if (row.IsSectionHeader || row.IsFavoriteGroupHeader ||
                        (source == CheatTabId.Settings && row.IsHeader))
                        break;
                    children.Add(row);
                }
                if (children.Count == 0)
                    continue;

                string key = scope + ":" + (collectionId == null ? "" : collectionId + ":") +
                    source + ":" + header.Name;
                bool collapsed = CollapsedSections.Contains(key);
                foreach (ItemVM row in children)
                    row.SetRowVisible(!collapsed);

                header.BindCollapse(collapsed, hide =>
                {
                    InformationManager.HideTooltip();
                    if (hide)
                        CollapsedSections.Add(key);
                    else
                        CollapsedSections.Remove(key);
                    foreach (ItemVM row in children)
                        row.SetRowVisible(!hide);
                });
            }
        }

        private MBBindingList<ItemVM> CreateEmptyFavorites()
        {
            var rows = new MBBindingList<ItemVM>();
            if (_collectionId == null)
                rows.Add(new HeaderVM("Избранное пока пусто",
                    "Нажмите звёздочку рядом с нужной функцией в любой вкладке читов."));
            else
                rows.Add(new HeaderVM("Коллекция пока пуста",
                    "Откройте «Все», нажмите стрелку рядом с нужным читом и выберите эту коллекцию."));
            return rows;
        }

        private void RemoveFromFavorites(ItemVM item)
        {
            if (!IsFavoritesSelected) return;
            // Перестраиваем только избранное, чтобы не оставить пустые разделы
            // или ссылки на уже удалённые строки.
            ExecuteCancelCollectionOperation();
            SelectTab(_selectedTab);
        }

        // ==========================================
        // ПОЛУЧЕНИЕ СПИСКА ВКЛАДКИ
        // ==========================================

        private MBBindingList<ItemVM> GetTabItems(
            CheatTabId id)
        {
            switch (id)
            {
                case CheatTabId.Player:
                    return PlayerItems;

                case CheatTabId.Party:
                    return PartyItems;

                case CheatTabId.Clan:
                    return ClanItems;

                case CheatTabId.Kingdom:
                    return KingdomItems;

                case CheatTabId.World:
                    return WorldItems;

                case CheatTabId.Battle:
                    return BattleItems;

                case CheatTabId.Naval:
                    return NavalItems;

                case CheatTabId.Smithing:
                    return SmithingItems;

                case CheatTabId.Catalog:
                    return CatalogItems;

                case CheatTabId.Settings:
                    return SettingsItems;

                default:
                    return null;
            }
        }

        // ==========================================
        // СОЗДАНИЕ СОДЕРЖИМОГО
        // ==========================================

        private static void BuildTab(
            CheatTabId id,
            FavoriteItemBuilder items)
        {
            switch (id)
            {
                case CheatTabId.Player:
                    PlayerTabVM.Build(items);
                    break;

                case CheatTabId.Party:
                    PartyTabVM.Build(items);
                    break;

                case CheatTabId.Clan:
                    ClanTabVM.Build(items);
                    break;

                case CheatTabId.Kingdom:
                    KingdomTabVM.Build(items);
                    break;

                case CheatTabId.World:
                    WorldTabVM.Build(items);
                    break;

                case CheatTabId.Battle:
                    BattleTabVM.Build(items);
                    break;

                case CheatTabId.Naval:
                    NavalTabVM.Build(items);
                    break;

                case CheatTabId.Smithing:
                    SmithingTabVM.Build(items);
                    break;

                case CheatTabId.Catalog:
                    CatalogTabVM.Build(items);
                    break;

            }
        }

        // ==========================================
        // ЗАКРЫТИЕ МЕНЮ
        // ==========================================

        public void ExecuteDone()
        {
            CrownCheatUI.Close();
        }
    }
}
