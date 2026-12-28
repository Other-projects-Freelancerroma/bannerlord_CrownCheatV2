using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class KingdomTabVM
    {
        public static void Build(
            FavoriteItemBuilder items)
        {
            // ======================================
            // ВНУТРЕННЯЯ ПОЛИТИКА
            // ======================================

            items.Add(
                new HeaderVM("Внутренняя политика"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.KingdomInfiniteInfluence,
                "Бесплатные политические и армейские " +
                "действия, даже при отрицательном влиянии.",
                "Бесконечное влияние недоступно");

            // ======================================
            // АБСОЛЮТНАЯ ПОДДЕРЖКА
            // ======================================

            CheatControlBuilder.Add(
                items,
                CheatKeys.KingdomAbsoluteSupport,
                "Гарантирует победу решения, " +
                "поддержанного игроком.",
                "Абсолютная поддержка недоступна");

            // ======================================
            // ЕЖЕДНЕВНЫЙ ПРИРОСТ ВЛИЯНИЯ
            // ======================================

            CheatControlBuilder.AddCustom(
                items,
                CheatKeys.KingdomDailyInfluence,
                name => new DailyInfluenceVM(name),
                "Ежедневный прирост влияния недоступен");

            // ======================================
            // ВНЕШНЯЯ ПОЛИТИКА
            // ======================================

            items.Add(new HeaderVM("Внешняя политика"));

            items.AddControl("Block.KingdomDiplomacy",
                () => new KingdomDiplomacyVM(),
                "Внешняя политика дипломатия война мир объявить " +
                "заключить расторгнуть военный союз альянс " +
                "торговое соглашение договор королевства");

            // ======================================
            // ПЕРЕДАЧА ПОСЕЛЕНИЙ
            // ======================================

            items.Add(
                new HeaderVM("Передача поселений"));

            items.AddControl("Block.SettlementTransfer",
                () => new SettlementTransferVM());
        }
    }
}