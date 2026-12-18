using System;
using System.Collections.Generic;
using System.Linq;

using CrownCheatV2.Core;
using CrownCheatV2.UI;

using Helpers;

using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace CrownCheatV2.Logic.Actions
{
    // ==========================================
    // ПРИНАДЛЕЖНОСТЬ ВОЙСК
    // ==========================================

    internal sealed class RecruitOrigin
    {
        public string Name { get; }

        public CultureObject Culture { get; }

        public List<CharacterObject> Troops { get; }

        public RecruitOrigin(
            string name,
            CultureObject culture,
            List<CharacterObject> troops)
        {
            Name = name;
            Culture = culture;
            Troops = troops;
        }
    }

    // ==========================================
    // КАТЕГОРИЯ ВОЙСК
    // ==========================================

    internal sealed class RecruitCategory
    {
        public string Name { get; }

        public string OriginLabel { get; }

        public List<RecruitOrigin> Origins { get; } =
            new List<RecruitOrigin>();

        public RecruitCategory(
            string name,
            string originLabel)
        {
            Name = name;
            OriginLabel = originLabel;
        }
    }

    internal static class TroopRecruitAction
    {
        public const int DefaultCount = 100;
        public const int MaxCount = 1000;

        // ==========================================
        // СОЗДАНИЕ КАТАЛОГА
        // ==========================================

        internal static List<RecruitCategory>
            GetCategories()
        {
            var result =
                new List<RecruitCategory>();

            if (Campaign.Current == null ||
                Game.Current?.ObjectManager == null)
            {
                return result;
            }

            List<CharacterObject> allTroops =
                SortTroops(CharacterObject.All);

            List<CultureObject> cultures =
                Game.Current.ObjectManager
                    .GetObjectTypeList<CultureObject>()
                    .Where(culture =>
                        culture != null &&
                        culture.Name != null)
                    .OrderBy(culture =>
                        culture.Name.ToString())
                    .ToList();

            // Используем штатный список кланов
            // текущей кампании.

            List<Clan> clans =
                Clan.All
                    .Where(clan =>
                        clan != null &&
                        clan.Name != null)
                    .OrderBy(clan =>
                        clan.Name.ToString())
                    .ToList();

            // ======================================
            // ВОЙСКА ГОСУДАРСТВ
            // ======================================

            var kingdomTroops =
                new RecruitCategory(
                    "Войска государств",
                    "Культура");

            foreach (CultureObject culture in cultures)
            {
                if (!culture.IsMainCulture ||
                    culture.IsBandit)
                {
                    continue;
                }

                var roots =
                    new List<CharacterObject>
                    {
                        culture.BasicTroop,
                        culture.EliteBasicTroop
                    };

                // Морские подразделения, которые
                // находятся вне обычных деревьев.

                roots.AddRange(
                    allTroops.Where(troop =>
                        troop.Culture == culture &&
                        troop.IsMariner &&
                        troop.Occupation ==
                            Occupation.Soldier));

                AddOrigin(
                    kingdomTroops,
                    culture.Name.ToString(),
                    culture,
                    CollectTroopTree(roots));
            }

            AddCategory(
                result,
                kingdomTroops,
                "Все культуры");

            // ======================================
            // МАЛЫЕ КЛАНЫ
            // ======================================

            var minorFactions =
                new RecruitCategory(
                    "Малые кланы",
                    "Клан");

            foreach (Clan clan in clans)
            {
                if (clan == Clan.PlayerClan ||
                    !clan.IsMinorFaction ||
                    clan.IsBanditFaction)
                {
                    continue;
                }

                // Только специальные подразделения,
                // принадлежащие этому малому клану.
                //
                // Не используем BasicTroop и шаблон
                // обычного отряда клана.

                if (clan.MinorFactionCharacterTemplates
                    == null)
                {
                    continue;
                }

                AddOrigin(
                    minorFactions,
                    clan.Name.ToString(),
                    clan.Culture,
                    clan.MinorFactionCharacterTemplates);
            }

            AddCategory(
                result,
                minorFactions,
                "Все малые кланы");

            // ======================================
            // БАНДИТЫ
            // ======================================

            var bandits =
                new RecruitCategory(
                    "Бандиты",
                    "Группировка");

            var assignedBandits =
                new HashSet<string>(
                    StringComparer.Ordinal);

            // Сначала берём непосредственный
            // состав отрядов бандитских кланов.

            foreach (Clan clan in clans)
            {
                if (!clan.IsBanditFaction)
                    continue;

                List<CharacterObject> factionTroops =
                    SortTroops(
                        GetTemplateTroops(
                            clan.DefaultPartyTemplate)
                            .Where(IsBanditTroop));

                AddOrigin(
                    bandits,
                    clan.Name.ToString(),
                    clan.Culture,
                    factionTroops);

                foreach (CharacterObject troop
                         in factionTroops)
                {
                    assignedBandits.Add(
                        troop.StringId);
                }
            }

            // Затем добавляем остальных бандитов
            // и пиратов, ещё не вошедших в каталог.

            var remainingBandits =
                allTroops.Where(troop =>
                    IsBanditTroop(troop) &&
                    !assignedBandits.Contains(
                        troop.StringId));

            AddOriginsByCulture(
                bandits,
                remainingBandits);

            AddCategory(
                result,
                bandits,
                "Все группировки");

            // ======================================
            // НАЁМНИКИ
            // ======================================

            var mercenaries =
                new RecruitCategory(
                    "Наёмники",
                    "Принадлежность");

            AddOrigin(
                mercenaries,
                "Все наёмники",
                null,
                allTroops.Where(troop =>
                    troop.Occupation ==
                        Occupation.Mercenary));

            AddCategory(
                result,
                mercenaries);

            // ======================================
            // ОХРАНА КАРАВАНОВ
            // ======================================

            var caravanGuards =
                new RecruitCategory(
                    "Охрана караванов",
                    "Культура");

            var assignedCaravanGuards =
                new HashSet<string>(
                    StringComparer.Ordinal);

            foreach (CultureObject culture in cultures)
            {
                if (!culture.IsMainCulture ||
                    culture.IsBandit)
                {
                    continue;
                }

                var guards =
                    new List<CharacterObject>();

                if (culture.CaravanGuard != null)
                {
                    guards.Add(
                        culture.CaravanGuard);
                }

                // Обычные караваны.

                if (culture.CaravanPartyTemplates
                    != null)
                {
                    foreach (PartyTemplateObject template
                             in culture.CaravanPartyTemplates)
                    {
                        guards.AddRange(
                            GetTemplateTroops(template)
                                .Where(IsCombatTroop));
                    }
                }

                // Усиленные караваны.

                if (culture.EliteCaravanPartyTemplates
                    != null)
                {
                    foreach (PartyTemplateObject template
                             in culture.EliteCaravanPartyTemplates)
                    {
                        guards.AddRange(
                            GetTemplateTroops(template)
                                .Where(IsCombatTroop));
                    }
                }

                guards.AddRange(
                    allTroops.Where(troop =>
                        troop.Culture == culture &&
                        troop.Occupation ==
                            Occupation.CaravanGuard));

                // Не включаем глав караванов.

                guards.RemoveAll(troop =>
                    troop == culture.CaravanMaster);

                List<CharacterObject> validGuards =
                    SortTroops(guards);

                AddOrigin(
                    caravanGuards,
                    culture.Name.ToString(),
                    culture,
                    validGuards);

                foreach (CharacterObject troop
                         in validGuards)
                {
                    assignedCaravanGuards.Add(
                        troop.StringId);
                }
            }

            // Дополнительные охранники,
            // не найденные в шаблонах.

            AddOriginsByCulture(
                caravanGuards,
                allTroops.Where(troop =>
                    troop.Occupation ==
                        Occupation.CaravanGuard &&
                    !assignedCaravanGuards.Contains(
                        troop.StringId)));

            AddCategory(
                result,
                caravanGuards,
                "Все культуры");

            // ======================================
            // ПРОЧИЕ БОЙЦЫ
            // ======================================

            var assignedTroops =
                new HashSet<string>(
                    result
                        .SelectMany(category =>
                            category.Origins)
                        .SelectMany(origin =>
                            origin.Troops)
                        .Select(troop =>
                            troop.StringId),
                    StringComparer.Ordinal);

            var otherTroops =
                new RecruitCategory(
                    "Прочие бойцы",
                    "Культура");

            // Здесь остаются только видимые
            // игровые боевые подразделения,
            // не вошедшие в другие категории.

            AddOriginsByCulture(
                otherTroops,
                allTroops.Where(troop =>
                    IsCombatTroop(troop) &&
                    !assignedTroops.Contains(
                        troop.StringId)));

            AddCategory(
                result,
                otherTroops,
                "Все культуры");

            // ======================================
            // ВСЕ БОЙЦЫ
            // ======================================

            var allCategory =
                new RecruitCategory(
                    "Все бойцы",
                    "Принадлежность");

            AddOrigin(
                allCategory,
                "Без ограничений",
                null,
                result
                    .SelectMany(category =>
                        category.Origins)
                    .SelectMany(origin =>
                        origin.Troops));

            AddCategory(
                result,
                allCategory);

            return result;
        }

        // ==========================================
        // СОСТАВ ШАБЛОНА ОТРЯДА
        // ==========================================

        private static IEnumerable<CharacterObject>
            GetTemplateTroops(
                PartyTemplateObject template)
        {
            if (template == null ||
                template.Stacks == null)
            {
                yield break;
            }

            foreach (PartyTemplateStack stack
                     in template.Stacks)
            {
                if (stack.Character != null)
                {
                    yield return stack.Character;
                }
            }
        }

        // ==========================================
        // ДЕРЕВО РАЗВИТИЯ ВОЙСК
        // ==========================================

        private static List<CharacterObject>
            CollectTroopTree(
                IEnumerable<CharacterObject> roots)
        {
            var visited =
                new HashSet<CharacterObject>();

            var pending =
                new Stack<CharacterObject>(
                    roots.Where(troop =>
                        troop != null));

            while (pending.Count > 0)
            {
                CharacterObject troop =
                    pending.Pop();

                if (troop == null ||
                    !visited.Add(troop))
                {
                    continue;
                }

                if (troop.UpgradeTargets == null)
                    continue;

                foreach (CharacterObject upgrade
                         in troop.UpgradeTargets)
                {
                    if (upgrade != null)
                    {
                        pending.Push(upgrade);
                    }
                }
            }

            return SortTroops(visited);
        }

        // ==========================================
        // ПРОВЕРКА ДОПУСТИМОСТИ БОЙЦА
        // ==========================================

        private static bool IsRecruitable(
            CharacterObject troop)
        {
            return troop != null
                && !troop.IsHero
                && !troop.IsTemplate
                && !troop.IsChildTemplate
                && !troop.IsObsolete
                && troop.IsOriginalCharacter
                && !troop.HiddenInEncyclopedia
                && !troop.IsNotTransferableInPartyScreen
                && !string.IsNullOrEmpty(troop.StringId)
                && troop.Name != null;
        }

        // ==========================================
        // ПРОВЕРКА БОЕВОЙ РОЛИ
        // ==========================================

        private static bool IsCombatTroop(
            CharacterObject troop)
        {
            if (!IsRecruitable(troop))
                return false;

            switch (troop.Occupation)
            {
                case Occupation.Soldier:
                case Occupation.Bandit:
                case Occupation.Mercenary:
                case Occupation.CaravanGuard:
                case Occupation.Gangster:
                    return true;

                default:
                    return false;
            }
        }

        private static bool IsBanditTroop(
            CharacterObject troop)
        {
            if (!IsRecruitable(troop))
                return false;

            if (troop.Occupation == Occupation.Bandit)
                return true;

            // Учитываем специальные морские
            // бандитские подразделения.

            CultureObject culture =
                troop.Culture as CultureObject;

            return culture != null
                && culture.IsBandit
                && IsCombatTroop(troop);
        }

        // ==========================================
        // СОРТИРОВКА И УДАЛЕНИЕ ДУБЛИКАТОВ
        // ==========================================

        private static List<CharacterObject>
            SortTroops(
                IEnumerable<CharacterObject> troops)
        {
            return troops
                .Where(IsRecruitable)
                .GroupBy(
                    troop => troop.StringId,
                    StringComparer.Ordinal)
                .Select(group => group.First())
                .OrderBy(troop => troop.Tier)
                .ThenBy(troop =>
                    troop.Name.ToString())
                .ThenBy(troop =>
                    troop.StringId)
                .ToList();
        }

        // ==========================================
        // СОЗДАНИЕ КАТЕГОРИИ
        // ==========================================

        private static void AddCategory(
            List<RecruitCategory> categories,
            RecruitCategory category,
            string allOriginsName = null)
        {
            if (category.Origins.Count == 0)
                return;

            if (!string.IsNullOrEmpty(allOriginsName) &&
                category.Origins.Count > 1)
            {
                List<CharacterObject> allTroops =
                    SortTroops(
                        category.Origins
                            .SelectMany(origin =>
                                origin.Troops));

                category.Origins.Insert(
                    0,
                    new RecruitOrigin(
                        allOriginsName,
                        null,
                        allTroops));
            }

            categories.Add(category);
        }

        // ==========================================
        // СОЗДАНИЕ ПРИНАДЛЕЖНОСТИ
        // ==========================================

        private static void AddOrigin(
            RecruitCategory category,
            string name,
            CultureObject culture,
            IEnumerable<CharacterObject> troops)
        {
            List<CharacterObject> sorted =
                SortTroops(troops);

            if (sorted.Count == 0)
                return;

            // Объединяем одинаковые названия
            // группировок и удаляем повторения.

            RecruitOrigin existing =
                category.Origins.FirstOrDefault(
                    origin =>
                        string.Equals(
                            origin.Name,
                            name,
                            StringComparison.Ordinal));

            if (existing != null)
            {
                List<CharacterObject> merged =
                    SortTroops(
                        existing.Troops.Concat(sorted));

                existing.Troops.Clear();

                existing.Troops.AddRange(merged);

                return;
            }

            category.Origins.Add(
                new RecruitOrigin(
                    name,
                    culture,
                    sorted));
        }

        private static void AddOriginsByCulture(
            RecruitCategory category,
            IEnumerable<CharacterObject> troops)
        {
            var groups =
                SortTroops(troops)
                    .GroupBy(troop =>
                        troop.Culture as CultureObject)
                    .OrderBy(group =>
                        group.Key?.Name?.ToString()
                        ?? "Без культуры");

            foreach (var group in groups)
            {
                string name =
                    group.Key?.Name?.ToString()
                    ?? "Без культуры";

                AddOrigin(
                    category,
                    name,
                    group.Key,
                    group);
            }
        }

        // ==========================================
        // ОТКРЫТИЕ ШТАТНОГО ЭКРАНА ОТРЯДА
        // ==========================================

        internal static void Open(
            IEnumerable<CharacterObject> troops,
            int count)
        {
            if (Campaign.Current == null ||
                Hero.MainHero == null ||
                !(GameStateManager.Current?.ActiveState
                    is MapState))
            {
                ShowMessage(
                    "Набор войск доступен на глобальной карте.");

                return;
            }

            MobileParty party =
                MobileParty.MainParty;

            if (Hero.MainHero.IsPrisoner ||
                party == null ||
                !party.IsActive ||
                party.MapEvent != null)
            {
                ShowMessage(
                    "Набор войск недоступен во время сражения или в плену.");

                return;
            }

            if (!CampaignCheats.IsPartySuitableToUseCheat(
                    PartyBase.MainParty,
                    false))
            {
                ShowMessage(
                    "Сейчас открыть набор войск невозможно.");

                return;
            }

            if (count < 1 ||
                count > MaxCount)
            {
                ShowMessage(
                    "Введите количество от 1 до "
                    + MaxCount + ".");

                return;
            }

            try
            {
                List<CharacterObject> selectedTroops =
                    SortTroops(troops);

                if (selectedTroops.Count == 0)
                {
                    ShowMessage(
                        "По выбранным фильтрам бойцы не найдены.");

                    return;
                }

                // Создаём временный список войск.
                //
                // Не создаём MobileParty.
                // Не добавляем бойцов напрямую
                // в основной отряд игрока.

                TroopRoster roster =
                    TroopRoster.CreateDummyTroopRoster();

                foreach (CharacterObject troop
                         in selectedTroops)
                {
                    roster.AddToCounts(
                        troop,
                        count,
                        false,
                        0,
                        0,
                        true,
                        -1);
                }

                InformationManager.HideTooltip();

                CrownCheatUI.Close();

                // Открываем ванильный экран
                // получения бойцов.

                PartyScreenHelper.OpenScreenAsReceiveTroops(
                    roster,
                    new TextObject("Набор войск"),
                    null);

                CheatLogger.Info(
                    "Troop catalog opened. Types: "
                    + selectedTroops.Count
                    + ", count per type: "
                    + count);
            }
            catch (Exception exception)
            {
                CheatLogger.Error(
                    "Failed to open troop recruitment catalog.",
                    exception);

                ShowMessage(
                    "Не удалось открыть набор войск. "
                    + "Проверьте журнал CrownCheatV2.");
            }
        }

        private static void ShowMessage(
            string message)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(message));
        }
    }
}