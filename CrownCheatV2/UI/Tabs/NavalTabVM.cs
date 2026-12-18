using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Naval;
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

            if (PatchManager.IsNavalShipInvulnerabilityAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Неуязвимость личного флота",
                        "Корабли личного отряда не получают " +
                        "повреждений корпуса и парусов, " +
                        "в том числе от огня и таранов. " +
                        "Работает только в реальных " +
                        "морских сражениях. Не распространяется " +
                        "на союзников и автобитвы.",
                        NavalShipInvulnerabilityPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Неуязвимость флота недоступна"));
            }

            // ======================================
            // УЛУЧШЕНИЯ КОРАБЛЕЙ
            // ======================================

            items.Add(
                new HeaderVM("Улучшения кораблей"));

            items.Add(
                new FigureheadUnlockVM());

            if (PatchManager.IsNavalAllUpgradePiecesAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Все детали в любом порту",
                        "Позволяет устанавливать все совместимые " +
                        "торговые детали кораблей независимо " +
                        "от культуры поселения и уровня верфи. " +
                        "Стоимость улучшений не изменяется.",
                        NavalAllUpgradePiecesPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Доступность деталей недоступна"));
            }
        }
    }
}