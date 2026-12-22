using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;
using CrownCheatV2.Settings;
using CrownCheatV2.UI.Components;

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

            CheatControlBuilder.AddCustom(
                items,
                CheatKeys.PlayerNoFatalIllness,
                name => new PlayerIllnessOptionVM(name),
                "Защита от болезни недоступна");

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
            // ОБУЧЕНИЕ НАВЫКАМ
            // ======================================

            items.Add(
                new HeaderVM("Обучение навыкам"));

            if (PatchManager.IsSkillExperienceMultiplierAvailable)
            {
                items.Add(
                    new SkillLearningVM());
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Ускоренное обучение недоступно"));
            }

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
                "Главный герой может создавать оружие " +
                "и выполнять кузнечные заказы без " +
                "расхода материалов.",
                "Ковка без расхода материалов недоступна");

            items.Add(
                new SmithingUnlockVM());
        }
    }
}