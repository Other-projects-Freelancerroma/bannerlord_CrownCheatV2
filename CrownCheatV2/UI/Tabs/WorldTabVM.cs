using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.World;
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

            if (PatchManager.IsNoRelationLossAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Без потери отношений",
                        "Предотвращает ухудшение отношений " +
                        "с главным героем вследствие игровых действий. " +
                        "Повышение отношений и ручное изменение " +
                        "через чит-меню остаются доступными.",
                        NoRelationLossPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита отношений недоступна"));
            }

            if (PatchManager.IsAlwaysPersuadeAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Всегда убеждать",
                        "Гарантирует успешное убеждение в диалогах. " +
                        "Аргументы, допускающие критический успех, " +
                        "всегда завершаются критическим успехом.",
                        AlwaysPersuadePatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Гарантированное убеждение недоступно"));
            }

            // ======================================
            // ПРЕСТУПНОСТЬ
            // ======================================

            items.Add(
                new HeaderVM("Преступность"));

            items.Add(
                new CrimeManagerVM());

            if (PatchManager.IsNoCrimeAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Без авторитета преступника",
                        "Преступный рейтинг главного героя " +
                        "не увеличивается ни у одной фракции. " +
                        "Естественное снижение рейтинга " +
                        "остаётся ванильным.",
                        NoCrimePatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита от преступного рейтинга недоступна"));
            }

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

            if (PatchManager.IsTradeExperienceAvailable)
            {
                items.Add(
                    new SliderVM(
                        "Опыт от торговли",
                        "Множитель опыта торговли главного героя, " +
                        "получаемого за прибыльные торговые сделки. " +
                        "1 — ванильное обучение. " +
                        "Деньги и стоимость товаров не изменяются.",
                        TradePatch.ExperienceKey,
                        TradePatch.MinMultiplier,
                        TradePatch.MaxMultiplier));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Ускоренное обучение торговле недоступно"));
            }

            if (PatchManager.IsNoTradePenaltyAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Без торгового штрафа",
                        "Убирает торговую наценку при покупке " +
                        "и штраф при продаже товаров главным героем. " +
                        "Спрос, предложение и рыночные цены " +
                        "продолжают рассчитываться по ванильным правилам.",
                        TradePatch.NoPenaltyKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Отмена торгового штрафа недоступна"));
            }
        }
    }
}