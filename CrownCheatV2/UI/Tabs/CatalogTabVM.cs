using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class CatalogTabVM
    {
        public static void Build(
            FavoriteItemBuilder items)
        {
            // ======================================
            // ЕЖЕДНЕВНЫЙ ДОХОД
            // ======================================

            items.Add(new HeaderVM("Доход"));

            items.AddControl(
                CheatKeys.CatalogDailyGoldEnabled,
                () => CheatControlBuilder.IsAvailable(
                    CheatKeys.CatalogDailyGoldEnabled)
                    ? (ItemVM)new DailyGoldVM()
                    : new HeaderVM("Ежедневный доход — недоступно"),
                "Ежедневный доход другие доходы динаров в день деньги золото");

            // ======================================
            // ЛИЧНАЯ КАЗНА
            // ======================================

            items.Add(
                new HeaderVM("Личная казна"));

            items.AddControl("Block.PersonalTreasury",
                () => new PersonalTreasuryVM());

            // ======================================
            // ЛИЧНЫЙ СКЛАД
            // ======================================

            items.Add(
                new HeaderVM("Личный склад"));

            items.AddControl("Block.PersonalStash",
                () => new PersonalStashVM());

            // ======================================
            // МАГАЗИН ПРЕДМЕТОВ
            // ======================================

            items.Add(
                new HeaderVM("Магазин предметов"));

            items.AddControl("Block.ItemCatalog",
                () => new ItemCatalogVM());
        }
    }
}