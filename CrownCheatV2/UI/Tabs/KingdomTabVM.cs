using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Kingdom;
using CrownCheatV2.UI.Components;
using CrownCheatV2.Settings;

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

            // Проверяем совместную доступность
            // всех групп бесконечного влияния.

            if (PatchManager.IsInfiniteInfluenceAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Бесконечное влияние",
                        "Бесплатные политические и армейские " +
                        "действия, даже при отрицательном влиянии.",
                        CheatKeys.KingdomInfiniteInfluence));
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
                        CheatKeys.KingdomAbsoluteSupport));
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
                        DailyInfluencePatch.SettingKey));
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