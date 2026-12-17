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

            // ======================================
            // БОЕВЫЕ СПОСОБНОСТИ
            // ======================================

            items.Add(
                new HeaderVM("Боевые способности"));

            // ======================================
            // УБИЙСТВО С ОДНОГО УДАРА
            // ======================================

            if (PatchManager.IsBattleOneHitKillAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Убийство с одного удара — ГГ",
                        "Успешные попадания главного героя " +
                        "ручным оружием выводят противников " +
                        "и их скакунов из строя с одного удара. " +
                        "Не усиливает урон по щитам, кораблям, " +
                        "воротам и осадным сооружениям.",
                        BattleOneHitKillPatch.PlayerKey));

                items.Add(
                    new OptionVM(
                        "Убийство с одного удара — отряд",
                        "Бойцы и спутники вашего личного отряда " +
                        "выводят противников и их скакунов " +
                        "из строя с одного успешного попадания. " +
                        "Не распространяется на главного героя " +
                        "и союзные отряды. Не влияет на автобитвы.",
                        BattleOneHitKillPatch.PartyKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Убийство с одного удара недоступно"));
            }

            // ======================================
            // ПРОБИТИЕ БЛОКА
            // ======================================

            if (PatchManager.IsBattleBlockPenetrationAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Пробитие блока — ГГ",
                        "Атаки главного героя пробивают блоки " +
                        "оружием и щитами. Стрелы, болты и " +
                        "метательные снаряды проходят сквозь " +
                        "защиту противника. Урон щитам " +
                        "остаётся ванильным. Совместимо с " +
                        "убийством с одного удара.",
                        BattleBlockPenetrationPatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Пробитие блока недоступно"));
            }

            // ======================================
            // РАССЕЧЕНИЕ
            // ======================================

            if (PatchManager.IsBattleCleaveAvailable)
            {
                items.Add(
                    new OptionVM(
                        "Рассечение — ГГ",
                        "Позволяет главному герою поражать " +
                        "нескольких противников одним взмахом " +
                        "оружия ближнего боя. Не увеличивает " +
                        "радиус атаки и базовый урон. " +
                        "Совместимо с пробитием блока и " +
                        "убийством с одного удара.",
                        BattleCleavePatch.SettingKey));
            }
            else
            {
                items.Add(
                    new HeaderVM(
                        "Рассечение недоступно"));
            }
        }
    }
}