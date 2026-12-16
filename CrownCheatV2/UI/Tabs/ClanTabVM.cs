using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Settlements;
using CrownCheatV2.UI.Components;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class ClanTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            items.Add(
                new HeaderVM("Поселения клана"));

            AddSlider(
                items,
                PatchManager.IsSettlementFoodAvailable,
                "Продовольствие в день",
                "Дополнительное продовольствие в городах " +
                "и замках вашего клана.",
                SettlementGrowthPatch.FoodKey);

            AddSlider(
                items,
                PatchManager.IsSettlementLoyaltyAvailable,
                "Верность в день",
                "Дополнительный ежедневный прирост " +
                "верности в городах и замках вашего клана.",
                SettlementGrowthPatch.LoyaltyKey);

            AddSlider(
                items,
                PatchManager.IsSettlementSecurityAvailable,
                "Безопасность в день",
                "Дополнительный ежедневный прирост " +
                "безопасности в городах и замках вашего клана.",
                SettlementGrowthPatch.SecurityKey);

            AddSlider(
                items,
                PatchManager.IsSettlementProsperityAvailable,
                "Благополучие в день",
                "Дополнительное благополучие городов и замков. " +
                "Деревни получают 20% бонуса в виде очагов.",
                SettlementGrowthPatch.ProsperityKey);

            AddSlider(
                items,
                PatchManager.IsSettlementMilitiaAvailable,
                "Ополчение в день",
                "Дополнительное ежедневное ополчение " +
                "в городах, замках и деревнях вашего клана.",
                SettlementGrowthPatch.MilitiaKey);
        }

        private static void AddSlider(
            MBBindingList<ItemVM> items,
            bool available,
            string name,
            string description,
            string settingKey)
        {
            if (!available)
            {
                items.Add(
                    new HeaderVM(
                        name + " — недоступно"));

                return;
            }

            items.Add(
                new SliderVM(
                    name,
                    description,
                    settingKey,
                    SettlementGrowthPatch.MinValue,
                    SettlementGrowthPatch.MaxValue));
        }
    }
}