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

            CheatControlBuilder.Add(
                items,
                CheatKeys.KingdomDailyInfluence,
                "Дополнительное влияние, начисляемое " +
                "клану игрока каждый игровой день. " +
                "При значении 0 бонус отключён.",
                "Ежедневный прирост влияния недоступен");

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