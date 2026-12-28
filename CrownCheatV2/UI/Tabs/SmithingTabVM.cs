using CrownCheatV2.Core;
using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class SmithingTabVM
    {
        public static void Build(
            FavoriteItemBuilder items)
        {
            // ======================================
            // КУЗНЕЧНОЕ ДЕЛО
            // ======================================

            items.Add(
                new HeaderVM("Кузнечное дело"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingInfiniteStamina,
                "Главный герой может ковать, переплавлять " +
                "оружие и очищать материалы без расхода " +
                "выносливости.",
                "Бесконечная выносливость недоступна");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingNoMaterialCost,
                "Главный герой может ковать оружие, выполнять заказы, " +
                "переплавлять оружие без угля и перерабатывать " +
                "материалы без расхода сырья. Переплавляемое " +
                "оружие расходуется как обычно.",
                "Ковка без расхода материалов недоступна");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingAllPartsAvailable,
                "Временно разрешает использовать все доступные в редакторе " +
                "кузнечные детали. Реальное изучение при ковке и переплавке " +
                "продолжается по правилам игры. При выключении неизученные " +
                "детали снова блокируются. Включайте и выключайте на карте " +
                "перед входом в кузницу.",
                "Временное открытие деталей недоступно");

            // Бонусы применяются только при свободной ручной ковке.
            items.Add(new HeaderVM("Характеристики изделий"));

            if (!PatchManager.IsSmithingWeaponStatsAvailable)
            {
                items.AddUnavailableHeader(new HeaderVM("Улучшение изделий недоступно"));
                return;
            }

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingSwingSpeed,
                "Прибавка к базовой скорости взмаха нового оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingThrustSpeed,
                "Прибавка к базовой скорости укола нового оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingSwingDamage,
                "Прибавка к базовому урону взмаха нового оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingThrustDamage,
                "Прибавка к базовому урону укола нового оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingHandling,
                "Прибавка к базовой управляемости нового оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            items.Add(new HeaderVM("Метательное оружие"));

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingMissileSpeed,
                "Прибавка к базовой скорости полёта нового метательного оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");

            CheatControlBuilder.Add(
                items,
                CheatKeys.SmithingMissileDamage,
                "Прибавка к базовому урону при броске нового метательного оружия. " +
                "0 — ваниль; 100 — удвоение базового значения. " +
                "Только новые изделия свободной ручной ковки.");
        }
    }
}
