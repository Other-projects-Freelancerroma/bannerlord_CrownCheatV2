using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class NavalTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // МОРСКИЕ СРАЖЕНИЯ
            // ======================================

            items.Add(
                new HeaderVM("Морские сражения"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.NavalShipInvulnerability,
                "Корабли личного отряда не получают " +
                "повреждений корпуса и парусов, " +
                "в том числе от огня и таранов. " +
                "Работает только в реальных " +
                "морских сражениях. Не распространяется " +
                "на союзников и автобитвы.",
                "Неуязвимость флота недоступна");

            // ======================================
            // УЛУЧШЕНИЯ КОРАБЛЕЙ
            // ======================================

            items.Add(
                new HeaderVM("Улучшения кораблей"));

            items.Add(
                new FigureheadUnlockVM());

            CheatControlBuilder.Add(
                items,
                CheatKeys.NavalAllUpgradePieces,
                "Позволяет устанавливать все совместимые " +
                "торговые детали кораблей независимо " +
                "от культуры поселения и уровня верфи. " +
                "Стоимость улучшений не изменяется.",
                "Доступность деталей недоступна");
        }
    }
}