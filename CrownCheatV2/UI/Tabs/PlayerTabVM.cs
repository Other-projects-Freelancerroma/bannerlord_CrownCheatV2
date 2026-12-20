using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;
using CrownCheatV2.UI.Components;
using CrownCheatV2.Settings;

using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class PlayerTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // ВОЗРАСТ
            // ======================================

            items.Add(
                new HeaderVM("Возраст"));

            items.Add(
                new AgeManagerVM());

            if (PatchManager.IsPlayerIllnessAvailable)
            {
                items.Add(
                    new PlayerIllnessOptionVM());
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Защита от болезни недоступна"));
            }

            // ======================================
            // РАЗВИТИЕ ПЕРСОНАЖА
            // ======================================

            items.Add(
                new HeaderVM("Развитие персонажа"));

            items.Add(
                new CharacterPointsVM(
                    "Очки характеристик",
                    CharacterPointsAction.AddAttributePoints));

            items.Add(
                new CharacterPointsVM(
                    "Очки фокуса",
                    CharacterPointsAction.AddFocusPoints));

            items.Add(
                new SkillExperienceVM());

            items.Add(
                new SkillPerkResetVM());

            items.Add(
                new PairedPerksVM());

            // ======================================
            // КУЗНЕЧНОЕ ДЕЛО
            // ======================================

            items.Add(
                new HeaderVM("Кузнечное дело"));

            if (PatchManager.IsSmithingStaminaAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Бесконечная выносливость",
                        "Главный герой может ковать, переплавлять "
                        + "оружие и очищать материалы без расхода "
                        + "выносливости.",
                        CheatKeys.SmithingInfiniteStamina));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Бесконечная выносливость недоступна"));
            }

            if (PatchManager.IsSmithingMaterialsAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Ковка без расхода материалов",
                        "Главный герой может создавать оружие "
                        + "и выполнять кузнечные заказы без "
                        + "расхода материалов.",
                        CheatKeys.SmithingNoMaterialCost));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Ковка без расхода материалов недоступна"));
            }

            items.Add(
                new SmithingUnlockVM());
        }
    }
}