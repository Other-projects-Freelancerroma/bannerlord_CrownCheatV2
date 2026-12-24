using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class CatalogTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            items.Add(
                new HeaderVM("Личный склад"));

            items.Add(
                new PersonalStashVM());

            items.Add(
                new HeaderVM("Магазин предметов"));

            items.Add(
                new ItemCatalogVM());
        }
    }
}