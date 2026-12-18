using CrownCheatV2.Core;
using CrownCheatV2.Logic.Actions;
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
        }
    }
}