using CrownCheatV2.Core;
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
        }
    }
}