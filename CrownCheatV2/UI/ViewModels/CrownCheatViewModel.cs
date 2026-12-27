using System;
using System.Diagnostics;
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
            ShowSectionTools ? 44f : 0f;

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
            var prepared = new Dictionary<CheatTabId, MBBindingList<ItemVM>>();

            if (favorites || search)
            {
                foreach (TabVM source in Tabs)
                {
                    if (source.Id == CheatTabId.Favorites ||
                        source.Id == CheatTabId.Search ||
                        source.Id == CheatTabId.Settings ||
                        source.Id == CheatTabId.Notes ||
                        (favorites && FavoritesStorage.GetKeys(source.Id + ":").Length == 0) ||
                        (search && !_onlyActiveCheats && string.IsNullOrWhiteSpace(_appliedSearchText)))
                        continue;

                    var rows = new MBBindingList<ItemVM>();
                    var builder = new FavoriteItemBuilder(source.Id, rows, favorites,
                        favorites ? (Action<ItemVM>)RemoveFromFavorites : null,
                        search ? _appliedSearchText : null, source.Name,
                        search && _onlyActiveCheats);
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
                    ConfigureSections(tab.Id, group.Key, group.Value);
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
            OnPropertyChanged(nameof(ContentTopMargin));

            _lastSelectedTabId = tab.Id;
            if (!IsNotesSelected)
                CrownCheatUI.QueueMenuScroll(tab.Id, search && _resetSearchScroll);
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
            MBBindingList<ItemVM> rows)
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

                string key = scope + ":" + source + ":" + header.Name;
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

        private static MBBindingList<ItemVM> CreateEmptyFavorites()
        {
            var rows = new MBBindingList<ItemVM>();
            rows.Add(new HeaderVM("Избранное пока пусто",
                "Нажмите звёздочку рядом с нужной функцией в любой вкладке читов."));
            return rows;
        }

        private void RemoveFromFavorites(ItemVM item)
        {
            if (_selectedTab?.Id != CheatTabId.Favorites)
                return;

            // Запоминаем фильтры до удаления компонента.
            SaveCatalogSelections();
            InformationManager.HideTooltip();

            MBBindingList<ItemVM> found = null;
            foreach (MBBindingList<ItemVM> list in _activeLists)
            {
                if (list.Contains(item))
                {
                    found = list;
                    break;
                }
            }
            if (found == null)
                return;

            found.Remove(item);

            // Убираем заголовки подразделов, оставшихся без читов.
            // Первый заголовок — название исходной вкладки.
            for (int i = found.Count - 1; i >= 1; i--)
            {
                if (!found[i].HasFavoriteKey &&
                    (i == found.Count - 1 || !found[i + 1].HasFavoriteKey))
                    found.RemoveAt(i);
            }

            if (found.Count <= 1)
            {
                found.Clear();
                _activeLists.Remove(found);
            }

            if (_activeLists.Count == 0)
            {
                _activeLists.Add(PlayerItems);
                foreach (ItemVM row in CreateEmptyFavorites())
                    PlayerItems.Add(row);
            }

            OnPropertyChanged(nameof(ShowSectionTools));
            OnPropertyChanged(nameof(ContentTopMargin));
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