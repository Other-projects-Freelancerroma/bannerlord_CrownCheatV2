using System.Diagnostics;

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

        private MBBindingList<ItemVM> _activeItems;

        public CrownCheatViewModel()
        {
            _campaign = Campaign.Current;

            Tabs = new MBBindingList<TabVM>();

            AddTab(CheatTabId.Player, "Персонаж");
            AddTab(CheatTabId.Party, "Отряд");
            AddTab(CheatTabId.Clan, "Клан");
            AddTab(CheatTabId.Kingdom, "Королевство");
            AddTab(CheatTabId.World, "Окружение");
            AddTab(CheatTabId.Battle, "Битва");
            AddTab(CheatTabId.Naval, "Флот");
            AddTab(CheatTabId.Smithing, "Кузница");
            AddTab(CheatTabId.Catalog, "Предметы");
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
            CatalogSelectionMemory.Capture(
                _campaign,
                _activeItems);
        }

        // ==========================================
        // ВЫБОР ВКЛАДКИ
        // ==========================================

        public void SelectTab(TabVM tab)
        {
            if (tab == null)
                return;

            MBBindingList<ItemVM> target =
                GetTabItems(tab.Id);

            if (target == null)
                return;

            Stopwatch timer = Stopwatch.StartNew();

            SaveCatalogSelections();

            InformationManager.HideTooltip();

            // Сначала создаём и настраиваем элементы
            // в списке, не привязанном к интерфейсу.
            MBBindingList<ItemVM> prepared =
                new MBBindingList<ItemVM>();

            BuildTab(tab.Id, prepared);

            CatalogSelectionMemory.Restore(
                _campaign,
                prepared);

            long prepareMs = timer.ElapsedMilliseconds;

            // Убираем только предыдущую вкладку.
            _activeItems?.Clear();

            if (_selectedTab != null)
                _selectedTab.IsSelected = false;

            _selectedTab = tab;
            _selectedTab.IsSelected = true;

            _activeItems = target;

            // В Gauntlet попадают уже готовые элементы.
            foreach (ItemVM item in prepared)
                target.Add(item);

            _lastSelectedTabId = tab.Id;

            long totalMs = timer.ElapsedMilliseconds;

            CheatLogger.Info(
                $"UI: tab={tab.Id}; rows={target.Count}; " +
                $"prepare={prepareMs} ms; " +
                $"publish={totalMs - prepareMs} ms; " +
                $"total={totalMs} ms.");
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
            MBBindingList<ItemVM> items)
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

                case CheatTabId.Settings:
                    SettingsTabVM.Build(items);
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