using CrownCheatV2.UI.Tabs;
using CrownCheatV2.UI.Components;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public class CrownCheatViewModel : ViewModel
    {
        private static CheatTabId _lastSelectedTabId = CheatTabId.Player;

        private TabVM _selectedTab;

        public CrownCheatViewModel()
        {
            Tabs = new MBBindingList<TabVM>();
            Items = new MBBindingList<ItemVM>();

            AddTab(CheatTabId.Player, "Персонаж");
            AddTab(CheatTabId.Party, "Отряд");
            AddTab(CheatTabId.Clan, "Клан");
            AddTab(CheatTabId.Kingdom, "Королевство");
            AddTab(CheatTabId.Settlement, "Поселение");
            AddTab(CheatTabId.World, "Окружение");
            AddTab(CheatTabId.Battle, "Битва");
            AddTab(CheatTabId.Naval, "Флот");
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

        [DataSourceProperty]
        public string FooterText => "Esc — закрыть";

        private void AddTab(CheatTabId id, string name)
        {
            Tabs.Add(new TabVM(id, name, SelectTab));
        }

        public void SelectTab(TabVM tab)
        {
            if (tab == null)
                return;

            if (_selectedTab != null)
                _selectedTab.IsSelected = false;

            InformationManager.HideTooltip();

            _selectedTab = tab;
            _selectedTab.IsSelected = true;

            Items.Clear();

            switch (tab.Id)
            {
                case CheatTabId.Player:
                    PlayerTabVM.Build(Items);
                    break;

                case CheatTabId.Party:
                    PartyTabVM.Build(Items);
                    break;

                case CheatTabId.Clan:
                    ClanTabVM.Build(Items);
                    break;

                case CheatTabId.Kingdom:
                    KingdomTabVM.Build(Items);
                    break;

                case CheatTabId.Settlement:
                    Items.Add(new HeaderVM("Управление поселением"));
                    break;

                case CheatTabId.World:
                    WorldTabVM.Build(Items);
                    break;

                case CheatTabId.Battle:
                    BattleTabVM.Build(Items);
                    break;

                case CheatTabId.Naval:
                    NavalTabVM.Build(Items);
                    break;

                case CheatTabId.Catalog:
                    CatalogTabVM.Build(Items);
                    break;

                case CheatTabId.Settings:
                    Items.Add(new HeaderVM("Диагностика"));

                    Items.Add(new OptionVM(
                        "Тест сохранения настроек",
                        "Проверка работы галочек и файла настроек.",
                        "UI_TestToggle"));

                    break;
            }

            _lastSelectedTabId = tab.Id;
        }

        public void ExecuteDone()
        {
            CrownCheatUI.Close();
        }
    }
}