using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class ClanTabVM
    {
        public static void Build(
            FavoriteItemBuilder items)
        {
            // ======================================
            // ЧЛЕНЫ КЛАНА
            // ======================================

            items.Add(new HeaderVM("Члены клана"));
            items.AddControl("Block.ClanHeroManager",
                () => new ClanHeroManagerVM());

            // ======================================
            // БЕЗОПАСНОСТЬ КЛАНА
            // ======================================

            items.Add(
                new HeaderVM("Безопасность клана"));

            if (CheatControlBuilder.IsAvailable(
                    CheatKeys.ClanPartiesSafe))
            {
                CheatControlBuilder.Add(
                    items,
                    CheatKeys.ClanPartiesSafe,
                    "Вражеские отряды не выбирают целью " +
                    "отряды членов вашего клана и не начинают " +
                    "новые нападения на них.");

                CheatControlBuilder.Add(
                    items,
                    CheatKeys.ClanCaravansSafe,
                    "Вражеские отряды не выбирают целью " +
                    "ваши караваны и не начинают " +
                    "новые нападения на них.");
            }
            else
            {
                items.AddUnavailableHeader(
                    new HeaderVM(
                        "Защита отрядов недоступна"));
            }

            // Защита деревень подключается
            // независимо от защиты отрядов.

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanVillagesSafe,
                "Вражеские отряды не выбирают деревни " +
                "вашего клана целью набега и не начинают " +
                "их разграбление. Уже начатые набеги " +
                "не прерываются.",
                "Защита деревень недоступна");

            // ======================================
            // СОДЕРЖАНИЕ
            // ======================================

            items.Add(new HeaderVM("Содержание"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanNoPartyWages,
                "Отменяет ежедневное жалование отдельных " +
                "военных отрядов вашего клана. Личный отряд, " +
                "караваны и гарнизоны управляются отдельно.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanNoCaravanWages,
                "Отменяет ежедневное жалование бойцов " +
                "караванов, принадлежащих членам вашего клана. " +
                "Торговля и пополнение денежных запасов " +
                "караванов остаются ванильными.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanNoGarrisonWages,
                "Отменяет ежедневное жалование гарнизонов " +
                "городов и замков вашего клана. " +
                "Автоматический найм остаётся ванильным.");

            // ======================================
            // ПОСЕЛЕНИЯ КЛАНА
            // ======================================

            items.Add(
                new HeaderVM("Поселения клана"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanConstructionSlider,
                "Множитель скорости строительства " +
                "в городах и замках вашего клана. " +
                "0 и 1 — ванильная скорость.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanExtraTownFood,
                "Дополнительное продовольствие в городах " +
                "и замках вашего клана.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanExtraTownLoyalty,
                "Дополнительный ежедневный прирост " +
                "верности в городах и замках вашего клана.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanExtraTownSecurity,
                "Дополнительный ежедневный прирост " +
                "безопасности в городах и замках вашего клана.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanExtraTownProsperity,
                "Дополнительное благополучие городов и замков. " +
                "Деревни получают 20% бонуса в виде очагов.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanExtraTownMilitia,
                "Дополнительное ежедневное ополчение " +
                "в городах, замках и деревнях вашего клана.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.ClanSettlementTaxMultiplier,
                "Увеличивает доходы от налогов городов, " +
                "замков и деревень вашего клана. " +
                "0 и 1 — ванильный доход.");
        }
    }
}