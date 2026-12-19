using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.ClanProtection;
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
            // ======================================
            // ЧЛЕНЫ СЕМЬИ И СПУТНИКИ
            // ======================================

            items.Add(new HeaderVM("Члены семьи"));
            items.Add(new ClanHeroManagerVM(false));

            items.Add(new HeaderVM("Спутники"));
            items.Add(new ClanHeroManagerVM(true));

            // ======================================
            // БЕЗОПАСНОСТЬ КЛАНА
            // ======================================

            items.Add(
                new HeaderVM("Безопасность клана"));

            if (PatchManager.IsClanPartyProtectionAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Безопасные отряды клана",
                        "Вражеские отряды не выбирают целью " +
                        "отряды членов вашего клана и не начинают " +
                        "новые нападения на них.",
                        ClanPartyProtectionPatch.PartiesKey));

                items.Add(
                    new OptionVM(
                        "Безопасные караваны",
                        "Вражеские отряды не выбирают целью " +
                        "ваши караваны и не начинают " +
                        "новые нападения на них.",
                        ClanPartyProtectionPatch.CaravansKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита отрядов недоступна"));
            }

            // Защита деревень подключается независимо
            // от защиты отрядов и караванов.

            if (PatchManager.IsClanVillageProtectionAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Безопасные деревни",
                        "Вражеские отряды не выбирают деревни " +
                        "вашего клана целью набега и не начинают " +
                        "их разграбление. Уже начатые набеги " +
                        "не прерываются.",
                        ClanVillageProtectionPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита деревень недоступна"));
            }

            // ======================================
            // ПОСЕЛЕНИЯ КЛАНА
            // ======================================

            items.Add(
                new HeaderVM("Поселения клана"));

            AddSlider(
                items,
                PatchManager.IsSettlementConstructionAvailable,
                "Скорость строительства",
                "Множитель скорости строительства " +
                "в городах и замках вашего клана. " +
                "0 и 1 — ванильная скорость.",
                SettlementEconomyPatch.ConstructionKey,
                SettlementEconomyPatch.MinValue,
                SettlementEconomyPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementFoodAvailable,
                "Продовольствие в день",
                "Дополнительное продовольствие в городах " +
                "и замках вашего клана.",
                SettlementGrowthPatch.FoodKey,
                SettlementGrowthPatch.MinValue,
                SettlementGrowthPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementLoyaltyAvailable,
                "Верность в день",
                "Дополнительный ежедневный прирост " +
                "верности в городах и замках вашего клана.",
                SettlementGrowthPatch.LoyaltyKey,
                SettlementGrowthPatch.MinValue,
                SettlementGrowthPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementSecurityAvailable,
                "Безопасность в день",
                "Дополнительный ежедневный прирост " +
                "безопасности в городах и замках вашего клана.",
                SettlementGrowthPatch.SecurityKey,
                SettlementGrowthPatch.MinValue,
                SettlementGrowthPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementProsperityAvailable,
                "Благополучие в день",
                "Дополнительное благополучие городов и замков. " +
                "Деревни получают 20% бонуса в виде очагов.",
                SettlementGrowthPatch.ProsperityKey,
                SettlementGrowthPatch.MinValue,
                SettlementGrowthPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementMilitiaAvailable,
                "Ополчение в день",
                "Дополнительное ежедневное ополчение " +
                "в городах, замках и деревнях вашего клана.",
                SettlementGrowthPatch.MilitiaKey,
                SettlementGrowthPatch.MinValue,
                SettlementGrowthPatch.MaxValue);

            AddSlider(
                items,
                PatchManager.IsSettlementTaxAvailable,
                "Множитель налогов",
                "Увеличивает доходы от налогов городов, " +
                "замков и деревень вашего клана. " +
                "0 и 1 — ванильный доход.",
                SettlementEconomyPatch.TaxKey,
                SettlementEconomyPatch.MinValue,
                SettlementEconomyPatch.MaxValue);
        }

        private static void AddSlider(
            MBBindingList<ItemVM> items,
            bool available,
            string name,
            string description,
            string settingKey,
            int minValue,
            int maxValue)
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
                    minValue,
                    maxValue));
        }
    }
}