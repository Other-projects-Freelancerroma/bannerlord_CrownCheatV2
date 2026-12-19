using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Kingdom;
using CrownCheatV2.UI.Components;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class KingdomTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // ВНУТРЕННЯЯ ПОЛИТИКА
            // ======================================

            items.Add(
                new HeaderVM("Внутренняя политика"));

            // Проверяем все группы патчей
            // бесконечного влияния.

            bool infiniteInfluenceAvailable =
                PatchManager.IsFreeVotingAvailable &&
                PatchManager.IsFreeProposalAvailable &&
                PatchManager.IsKingdomActionCostsAvailable &&
                PatchManager.IsArmyInfluenceAvailable &&
                PatchManager.IsKingdomAffordabilityAvailable;

            if (infiniteInfluenceAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Бесконечное влияние",
                        "Бесплатные политические и армейские " +
                        "действия, даже при отрицательном влиянии.",
                        "Kingdom_InfiniteInfluence"));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Бесконечное влияние недоступно"));
            }

            // ======================================
            // АБСОЛЮТНАЯ ПОДДЕРЖКА
            // ======================================

            if (PatchManager.IsAbsoluteSupportAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Абсолютная поддержка",
                        "Гарантирует победу решения, " +
                        "поддержанного игроком.",
                        "Kingdom_AbsoluteSupport"));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Абсолютная поддержка недоступна"));
            }

            // ======================================
            // ЕЖЕДНЕВНЫЙ ПРИРОСТ ВЛИЯНИЯ
            // ======================================

            if (PatchManager.IsDailyInfluenceAvailable)
            {
                items.Add(
                    new SliderVM(
                        "Влияние в день",
                        "Дополнительное влияние, начисляемое " +
                        "клану игрока каждый игровой день. " +
                        "При значении 0 бонус отключён.",
                        DailyInfluencePatch.SettingKey,
                        DailyInfluencePatch.MinValue,
                        DailyInfluencePatch.MaxValue));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Ежедневный прирост влияния недоступен"));
            }

            // ======================================
            // ПЕРЕДАЧА ПОСЕЛЕНИЙ
            // ======================================

            items.Add(
                new HeaderVM("Передача поселений"));

            items.Add(
                new SettlementTransferVM());
        }
    }
}