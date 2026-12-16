using CrownCheatV2.UI.Tabs;
using CrownCheatV2.UI.Components;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public class CrownCheatViewModel : ViewModel
    {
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
            AddTab(CheatTabId.Settings, "Настройки");

            if (Tabs.Count > 0)
            {
                SelectTab(Tabs[0]);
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

        public void SelectTab(TabVM tab)
        {
            if (tab == null)
                return;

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
                case CheatTabId.Player:
                    Items.Add(
                        new HeaderVM("Развитие персонажа"));
                    break;

                case CheatTabId.Party:
                    Items.Add(
                        new HeaderVM("Управление отрядом"));
                    break;

                case CheatTabId.Clan:
                    ClanTabVM.Build(Items);
                    break;

                case CheatTabId.Kingdom:
                    KingdomTabVM.Build(Items);
                    break;

                case CheatTabId.Settlement:
                    Items.Add(
                        new HeaderVM("Управление поселением"));
                    break;

                case CheatTabId.World:
                    Items.Add(
                        new HeaderVM("Взаимодействия"));
                    break;

                case CheatTabId.Battle:
                    Items.Add(
                        new HeaderVM("Боевые читы"));
                    break;

                case CheatTabId.Naval:
                    Items.Add(
                        new HeaderVM("Морские механики"));
                    break;

                case CheatTabId.Settings:
                    Items.Add(
                        new HeaderVM("Диагностика"));

                    Items.Add(
                        new OptionVM(
                            "Тест сохранения настроек",
                            "Проверка работы галочек и файла настроек.",
                            "UI_TestToggle"));

                    break;
            }
        }

        public void ExecuteDone()
        {
            CrownCheatUI.Close();
        }
    }
}