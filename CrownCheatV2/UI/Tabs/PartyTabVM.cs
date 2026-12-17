using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.ClanProtection;
using CrownCheatV2.Logic.Patches.Party;
using CrownCheatV2.UI.Components;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class PartyTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // БЕЗОПАСНОСТЬ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Безопасность отряда"));

            if (PatchManager.IsClanPartyProtectionAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Враги игнорируют",
                        "Вражеские отряды, армии и бандиты " +
                        "не выбирают ваш отряд целью нападения " +
                        "на суше и на море. " +
                        "Вы по-прежнему можете нападать сами.",
                        ClanPartyProtectionPatch.MainPartyKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита главного отряда недоступна"));
            }

            // ======================================
            // СНАБЖЕНИЕ ОТРЯДА
            // ======================================

            items.Add(
                new HeaderVM("Снабжение отряда"));

            if (PatchManager.IsPartyFoodConsumptionAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Бесконечное продовольствие",
                        "Отключает расход продовольствия " +
                        "главного отряда и защищает от голода. " +
                        "Запасы не расходуются на суше, " +
                        "на море и при снабжении армии.",
                        PartyFoodConsumptionPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Бесконечное продовольствие недоступно"));
            }

            // ======================================
            // ОСАДЫ
            // ======================================

            items.Add(
                new HeaderVM("Осады"));

            if (PatchManager.IsPartySiegeConstructionAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Моментальное строительство",
                        "Мгновенная подготовка осадного лагеря " +
                        "и строительство осадных орудий " +
                        "на стороне игрока.",
                        PartySiegeConstructionPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Моментальное строительство недоступно"));
            }
        }
    }
}