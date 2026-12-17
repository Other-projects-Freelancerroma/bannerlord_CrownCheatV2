using CrownCheatV2.Core;
using CrownCheatV2.Logic.Patches.Battle;
using CrownCheatV2.UI.Components;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Tabs
{
    internal static class BattleTabVM
    {
        public static void Build(
            MBBindingList<ItemVM> items)
        {
            // ======================================
            // НЕУЯЗВИМОСТЬ
            // ======================================

            items.Add(
                new HeaderVM("Неуязвимость"));

            if (PatchManager.IsBattleInvulnerabilityAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Бессмертие главного героя",
                        "Полная защита главного героя от урона, " +
                        "оглушения, сбивания с ног, падений, " +
                        "огня и утопления. Метательные снаряды " +
                        "пролетают насквозь, щит не повреждается.",
                        BattleInvulnerabilityPatch.PlayerKey));

                items.Add(
                    new OptionVM(
                        "Бессмертие скакуна главного героя",
                        "Полная защита скакуна главного героя " +
                        "от получаемого урона.",
                        BattleInvulnerabilityPatch.MountKey));

                items.Add(
                    new OptionVM(
                        "Бессмертие отряда",
                        "Полная защита бойцов, спутников и " +
                        "лошадей вашего личного отряда в битве. " +
                        "Не распространяется на главного героя, " +
                        "его скакуна и союзные отряды. " +
                        "Не влияет на автобитвы.",
                        BattleInvulnerabilityPatch.PartyKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Неуязвимость недоступна"));
            }
        }
    }
}