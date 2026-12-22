using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class WorldTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // ВЗАИМОДЕЙСТВИЯ
            // ======================================

            items.Add(
                new HeaderVM("Взаимодействия"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.GlobalNoRelationLoss,
                "Предотвращает ухудшение отношений " +
                "с главным героем вследствие игровых действий. " +
                "Повышение отношений и ручное изменение " +
                "через чит-меню остаются доступными.",
                "Защита отношений недоступна");

            CheatControlBuilder.Add(
                items,
                CheatKeys.GlobalAlwaysPersuade,
                "Гарантирует успешное убеждение в диалогах. " +
                "Аргументы, допускающие критический успех, " +
                "всегда завершаются критическим успехом.",
                "Гарантированное убеждение недоступно");

            // ======================================
            // ПРЕСТУПНОСТЬ
            // ======================================

            items.Add(
                new HeaderVM("Преступность"));

            items.Add(
                new CrimeManagerVM());

            CheatControlBuilder.Add(
                items,
                CheatKeys.GlobalNoCrime,
                "Преступный рейтинг главного героя " +
                "не увеличивается ни у одной фракции. " +
                "Естественное снижение рейтинга " +
                "остаётся ванильным.",
                "Защита от преступного рейтинга недоступна");

            // ======================================
            // ОТНОШЕНИЯ СО ЗНАТНЫМИ
            // ======================================

            items.Add(
                new HeaderVM("Отношения со знатными"));

            items.Add(
                new LordRelationManagerVM());

            // ======================================
            // ТОРГОВЛЯ
            // ======================================

            items.Add(
                new HeaderVM("Торговля"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.GlobalNoTradePenalty,
                "Убирает торговую наценку при покупке " +
                "и штраф при продаже товаров главным героем. " +
                "Спрос, предложение и рыночные цены " +
                "продолжают рассчитываться по ванильным правилам.",
                "Отмена торгового штрафа недоступна");
        }
    }
}