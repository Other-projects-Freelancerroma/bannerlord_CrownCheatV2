using CrownCheatV2.UI.Tabs;
using CrownCheatV2.UI.Components;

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

        public CrownCheatViewModel()
        {
            _campaign = Campaign.Current;

            Tabs = new MBBindingList<TabVM>();
            Items = new MBBindingList<ItemVM>();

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

        [DataSourceProperty]
        public MBBindingList<ItemVM> Items { get; }

        [DataSourceProperty]
        public string TitleText => "CROWN CHEAT V2";

        [DataSourceProperty]
        public string DoneText => "Готово";

        // ==========================================
        // СОЗДАНИЕ ВКЛАДКИ
        // ==========================================

        private void AddTab(
            CheatTabId id,
            string name)
        {
            Tabs.Add(
                new TabVM(
                    id,
                    name,
                    SelectTab));
        }

        // ==========================================
        // ЗАПОМИНАНИЕ ВЫБОРА В КАТАЛОГАХ
        // ==========================================

        internal void SaveCatalogSelections()
        {
            CatalogSelectionMemory.Capture(
                _campaign,
                Items);
        }

        // ==========================================
        // ВЫБОР ВКЛАДКИ
        // ==========================================

        public void SelectTab(TabVM tab)
        {
            if (tab == null)
                return;

            // Запоминаем выбор до удаления
            // содержимого предыдущей вкладки.

            SaveCatalogSelections();

            if (_selectedTab != null)
            {
                _selectedTab.IsSelected = false;
            }

            InformationManager.HideTooltip();

            _selectedTab = tab;
            _selectedTab.IsSelected = true;

            Items.Clear();

            switch (tab.Id)
            {
                // ==================================
                // ПЕРСОНАЖ
                // ==================================

                case CheatTabId.Player:
                    PlayerTabVM.Build(Items);
                    break;

                // ==================================
                // ОТРЯД
                // ==================================

                case CheatTabId.Party:
                    PartyTabVM.Build(Items);
                    break;

                // ==================================
                // КЛАН
                // ==================================

                case CheatTabId.Clan:
                    ClanTabVM.Build(Items);
                    break;

                // ==================================
                // КОРОЛЕВСТВО
                // ==================================

                case CheatTabId.Kingdom:
                    KingdomTabVM.Build(Items);
                    break;

                // ==================================
                // ОКРУЖЕНИЕ
                // ==================================

                case CheatTabId.World:
                    WorldTabVM.Build(Items);
                    break;

                // ==================================
                // БИТВА
                // ==================================

                case CheatTabId.Battle:
                    BattleTabVM.Build(Items);
                    break;

                // ==================================
                // ФЛОТ
                // ==================================

                case CheatTabId.Naval:
                    NavalTabVM.Build(Items);
                    break;

                // ==================================
                // КУЗНИЦА
                // ==================================

                case CheatTabId.Smithing:
                    SmithingTabVM.Build(Items);
                    break;

                // ==================================
                // ПРЕДМЕТЫ
                // ==================================

                case CheatTabId.Catalog:
                    CatalogTabVM.Build(Items);
                    break;

                // ==================================
                // НАСТРОЙКИ
                // ==================================

                case CheatTabId.Settings:
                    SettingsTabVM.Build(Items);
                    break;
            }

            // Восстанавливаем запомненный выбор
            // после создания новой вкладки.

            CatalogSelectionMemory.Restore(
                _campaign,
                Items);

            _lastSelectedTabId = tab.Id;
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