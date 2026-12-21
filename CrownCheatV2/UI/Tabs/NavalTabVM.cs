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
            // УПРАВЛЯЕМЫЙ КОРАБЛЬ
            // ======================================

            items.Add(
                new HeaderVM("Управляемый корабль"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.NavalShipPropulsion,
                "Множитель тяги парусов и вёсел " +
                "корабля личного отряда, которым " +
                "непосредственно управляет главный герой. " +
                "Увеличивает ускорение и скорость " +
                "перемещения. 0 и 1 — ванильная тяга.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.NavalShipManeuverability,
                "Множитель эффективности руля " +
                "непосредственно управляемого корабля. " +
                "Улучшает способность корабля " +
                "изменять направление движения. " +
                "0 и 1 — ванильная маневренность.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.NavalShipSailHandling,
                "Множитель скорости сворачивания, " +
                "разворачивания и поворота парусов " +
                "непосредственно управляемого корабля. " +
                "0 и 1 — ванильная скорость.");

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