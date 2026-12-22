using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.UI.ViewModels;

namespace CrownCheatV2.Settings
{
    internal static class SkillLearningSettings
    {
        internal sealed class Entry
        {
            public string SkillId { get; }

            public string Name { get; }

            public string Key { get; }

            internal Entry(
                string skillId,
                string name,
                string key = null)
            {
                SkillId = skillId;

                Name = name;

                Key = key ??
                    CheatKeys.PlayerSkillExperiencePrefix +
                    skillId;
            }
        }

        // ==========================================
        // КАТАЛОГ НАВЫКОВ
        // ==========================================

        internal static IReadOnlyList<Entry> All { get; } =
            Array.AsReadOnly(
                new Entry[]
                {
                    // Боевая сила

                    new Entry(
                        "OneHanded",
                        "Одноручное"),

                    new Entry(
                        "TwoHanded",
                        "Двуручное"),

                    new Entry(
                        "Polearm",
                        "Полэкс"),

                    // Контроль

                    new Entry(
                        "Bow",
                        "Лук"),

                    new Entry(
                        "Crossbow",
                        "Арбалет"),

                    new Entry(
                        "Throwing",
                        "Метательное"),

                    // Выносливость

                    new Entry(
                        "Riding",
                        "Езда верхом"),

                    new Entry(
                        "Athletics",
                        "Атлетика"),

                    new Entry(
                        "Crafting",
                        "Кузнечное дело"),

                    // Хитрость

                    new Entry(
                        "Scouting",
                        "Разведка"),

                    new Entry(
                        "Tactics",
                        "Тактика"),

                    new Entry(
                        "Roguery",
                        "Мошенничество"),

                    // Социальность

                    new Entry(
                        "Charm",
                        "Обаяние"),

                    new Entry(
                        "Leadership",
                        "Лидерство"),

                    // Сохраняем старый ключ торговли
                    // для совместимости конфигураций.

                    new Entry(
                        "Trade",
                        "Торговля",
                        CheatKeys.PlayerTradeExperienceMultiplier),

                    // Интеллект

                    new Entry(
                        "Steward",
                        "Управление"),

                    new Entry(
                        "Medicine",
                        "Медицина"),

                    new Entry(
                        "Engineering",
                        "Инженерное дело"),

                    // Морские навыки

                    new Entry(
                        "Mariner",
                        "Мореход"),

                    new Entry(
                        "Boatswain",
                        "Боцман"),

                    new Entry(
                        "Shipmaster",
                        "Капитан корабля")
                });

        private static readonly
            Dictionary<string, Entry> BySkillId =
                All.ToDictionary(
                    entry => entry.SkillId,
                    StringComparer.Ordinal);

        // ==========================================
        // ПОЛУЧЕНИЕ НАСТРОЙКИ НАВЫКА
        // ==========================================

        internal static bool TryGet(
            string skillId,
            out Entry entry)
        {
            entry = null;

            return skillId != null &&
                   BySkillId.TryGetValue(
                       skillId,
                       out entry);
        }

        // ==========================================
        // РЕГИСТРАЦИЯ МНОЖИТЕЛЕЙ
        // ==========================================

        internal static IEnumerable<CheatDefinition>
            CreateDefinitions()
        {
            foreach (Entry entry in All)
            {
                yield return new CheatDefinition(
                    entry.Key,
                    "Опыт: " + entry.Name,
                    CheatTabId.Player,
                    1,
                    10,
                    1,
                    1,
                    () => PatchManager
                        .IsSkillExperienceMultiplierAvailable);
            }
        }
    }
}