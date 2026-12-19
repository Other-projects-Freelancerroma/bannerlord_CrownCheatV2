using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class SettingsTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ==================================
            // АКТИВНЫЕ ЧИТЫ
            // ==================================

            items.Add(
                new HeaderVM(
                    "Активные читы"));

            SettingsManagerVM settingsManager =
                new SettingsManagerVM();

            items.Add(settingsManager);

            // ==================================
            // ИМЕНОВАННЫЕ КОНФИГУРАЦИИ
            // ==================================

            items.Add(
                new HeaderVM(
                    "Конфигурации"));

            items.Add(
                new CheatProfilesVM(
                    settingsManager.RefreshCounts));
        }
    }
}