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
            FavoriteItemBuilder items)
        {
            // ======================================
            // ВОЗРАСТ
            // ======================================

            items.Add(
                new HeaderVM("Возраст"));

            items.AddControl("Block.AgeManager",
                () => new AgeManagerVM());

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

            items.AddControl("Block.AttributePoints",
                () => new CharacterPointsVM(
                    "Очки характеристик",
                    CharacterPointsAction.AddAttributePoints));

            items.AddControl("Block.FocusPoints",
                () => new CharacterPointsVM(
                    "Очки фокуса",
                    CharacterPointsAction.AddFocusPoints));

            items.AddControl("Block.SkillExperience",
                () => new SkillExperienceVM());

            items.AddControl("Block.SkillPerkReset",
                () => new SkillPerkResetVM());

            items.AddControl("Block.PairedPerks",
                () => new PairedPerksVM());

            // ======================================
            // ОБУЧЕНИЕ НАВЫКАМ
            // ======================================

            items.Add(
                new HeaderVM("Обучение навыкам"));

            if (PatchManager.IsSkillExperienceMultiplierAvailable)
            {
                items.AddControl("Block.SkillLearning",
                () => new SkillLearningVM());
            }
            else
            {
                items.AddUnavailableHeader(
                    new HeaderVM(
                        "Ускоренное обучение недоступно"));
            }
        }
    }
}
