using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class CatalogTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // ЛИЧНАЯ КАЗНА
            // ======================================

            items.Add(
                new HeaderVM("Личная казна"));

            items.Add(
                new PersonalTreasuryVM());

            // ======================================
            // ЛИЧНЫЙ СКЛАД
            // ======================================

            items.Add(
                new HeaderVM("Личный склад"));

            items.Add(
                new PersonalStashVM());

            // ======================================
            // МАГАЗИН ПРЕДМЕТОВ
            // ======================================

            items.Add(
                new HeaderVM("Магазин предметов"));

            items.Add(
                new ItemCatalogVM());
        }
    }
}