using System;
using System.Collections.Generic;
using CrownCheatV2.Settings;
using CrownCheatV2.Logic.Behaviors;
using CrownCheatV2.UI.ViewModels;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.Components
{
    // Один источник содержимого вкладок. Фабрики нестандартных
    // элементов вызываются только если элемент действительно нужен.
    internal sealed class FavoriteItemBuilder
    {
        private readonly MBBindingList<ItemVM> _items;
        private readonly string _prefix;
        private readonly bool _onlyFavorites;
        private readonly Action<ItemVM> _onUnfavorite;
        private readonly Action<ItemVM> _onMoveFavorite;
        private readonly string _collectionId;
        private readonly HashSet<string> _remaining;
        private HeaderVM _pendingHeader;
        private string _sectionName = "";
        private readonly string _tabName;
        private readonly string[] _searchWords;
        private readonly bool _onlyActive;
        private bool IsFiltered => _onlyFavorites || _searchWords != null || _onlyActive;

        // Синонимы и подписи составных функций, у которых нет
        // единственной записи в CheatRegistry. Фабрики не вызываются
        // ради поиска, а новые блоки могут передать searchName в AddControl.
        private static readonly Dictionary<string, string> BlockSearchNames =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Block.AgeManager"] = "Возраст без старения омоложение",
                ["Block.AttributePoints"] = "Очки атрибутов характеристик",
                ["Block.FocusPoints"] = "Очки фокуса",
                ["Block.SkillExperience"] = "Опыт навыка добавить опыт",
                ["Block.SkillPerkReset"] = "Сброс умений перков",
                ["Block.PairedPerks"] = "Парные умения перки изучить",
                ["Block.SkillLearning"] = "Обучение навыкам множитель опыт прокачка",
                ["Block.PersonalGarrison"] = "Личный гарнизон резерв бойцов хранилище воинов",
                ["Block.TroopRecruiter"] = "Набор войск найм бойцов рекруты",
                ["Block.PersonalPrisonerStorage"] = "Хранилище пленников тюрьма темница",
                ["Block.PrisonerPersuasion"] = "Уговорить завербовать пленников вербовка",
                ["Block.WandererRecruiter"] = "Найм спутников странники",
                ["Block.ClanHeroManager"] = "Члены клана семья спутники возраст развитие навыки отношения защита старение смерть болезнь опыт навыка уровень навыка очки фокуса атрибутов характеристик сброс умений перков парные умения",
                ["Block.SettlementTransfer"] = "Передача поселений город замок владение",
                ["Block.CrimeManager"] = "Преступность преступный рейтинг изменить",
                ["Block.LordRelationManager"] = "Отношения со знатными лорды кланы",
                ["Block.NotableRelationManager"] = "Отношения с влиятельными лицами город деревня",
                ["Block.CharacterDeathManager"] = "Внезапная смерть персонажа",
                ["Block.PartyWoundAction"] = "Оглушить свой отряд ранить перевести в раненые",
                ["Block.ShipRecruiter"] = "Добавить корабль пополнение флота набор кораблей",
                ["Block.PersonalShipReserve"] = "Личный резерв флота хранилище кораблей",
                ["Block.ShipRepair"] = "Ремонт флота починка кораблей паруса",
                ["Block.FigureheadUnlock"] = "Носовые фигуры корабля открыть",
                ["Block.SmithingUnlock"] = "Открыть все детали оружия кузнечное дело",
                ["Block.PersonalTreasury"] = "Личная казна деньги золото хранилище",
                ["Block.PersonalStash"] = "Личный склад хранилище предметов инвентарь",
                ["Block.ItemCatalog"] = "Магазин предметов чит магазин каталог"
            };

        internal FavoriteItemBuilder(CheatTabId tab,
            MBBindingList<ItemVM> items, bool onlyFavorites,
            Action<ItemVM> onUnfavorite, string search = null, string tabName = null,
            bool onlyActive = false, string collectionId = null,
            Action<ItemVM> onMoveFavorite = null)
        {
            _items = items;
            _prefix = tab + ":";
            _onlyFavorites = onlyFavorites;
            _onlyActive = onlyActive;
            _onUnfavorite = onUnfavorite;
            _collectionId = collectionId;
            _onMoveFavorite = onMoveFavorite;
            _tabName = tabName ?? "";
            if (search != null)
                _searchWords = Normalize(search).Split(
                    new[] { ' ', '\t', '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries);
            if (onlyFavorites)
                _remaining = new HashSet<string>(
                    FavoritesStorage.GetKeys(_prefix, _collectionId), StringComparer.Ordinal);
        }

        private static string Normalize(string value) =>
            (value ?? "").ToLowerInvariant().Replace('ё', 'е');

        // Используем тот же критерий, что и счётчики настроек.
        // Составные блоки включаются, если активна хотя бы одна их настройка.
        private static bool IsActive(string key)
        {
            if (CheatRegistry.TryGet(key, out CheatDefinition definition))
                return definition.IsActive();

            switch (key)
            {
                case "Block.AgeManager":
                    return CheatRegistry.TryGet(CheatKeys.PlayerNoAging,
                        out CheatDefinition age) && age.IsActive();

                case "Block.SkillLearning":
                    foreach (SkillLearningSettings.Entry entry in SkillLearningSettings.All)
                        if (CheatRegistry.TryGet(entry.Key, out CheatDefinition skill) &&
                            skill.IsActive())
                            return true;
                    return false;

                case "Block.ClanHeroManager":
                    return ClanAgeProtection.ActiveCount > 0;

                default:
                    return false;
            }
        }

        internal bool Wants(string key, string searchName = null)
        {
            if (_onlyFavorites)
                return _remaining.Contains(_prefix + key);
            if (_onlyActive && !IsActive(key))
                return false;
            if (_searchWords == null || _searchWords.Length == 0)
                return _searchWords == null || _onlyActive;

            string label = searchName;
            if (label == null && CheatRegistry.TryGet(key, out CheatDefinition definition))
                label = definition.Name;
            if (label == null)
                BlockSearchNames.TryGetValue(key, out label);

            if (key == "Block.SkillLearning")
            {
                foreach (SkillLearningSettings.Entry entry in SkillLearningSettings.All)
                {
                    if (!_onlyActive ||
                        (CheatRegistry.TryGet(entry.Key, out CheatDefinition skill) &&
                         skill.IsActive()))
                        label += " " + entry.Name;
                }
            }

            string aliases = key.IndexOf("OneHit", StringComparison.OrdinalIgnoreCase) >= 0
                ? "ванхит ван хит один удар" : "";
            if (key.IndexOf("Invulnerab", StringComparison.OrdinalIgnoreCase) >= 0)
                aliases += " бессмертие неуязвимость";
            string haystack = Normalize(label + " " + _sectionName + " " +
                _tabName + " " + aliases);
            foreach (string word in _searchWords)
                if (haystack.IndexOf(word, StringComparison.Ordinal) < 0)
                    return false;
            return _searchWords.Length > 0;
        }

        internal void Add(HeaderVM header)
        {
            header.IsSectionHeader = true;
            _sectionName = header.Name;
            if (IsFiltered)
                _pendingHeader = header;
            else
                _items.Add(header);
        }

        internal void AddUnavailableHeader(HeaderVM header)
        {
            if (!IsFiltered)
                _items.Add(header);
        }

        internal void AddControl(string key, Func<ItemVM> factory, string searchName = null)
        {
            if (!Wants(key, searchName))
                return;

            ItemVM item = factory();
            if (item == null)
                return;

            if (IsFiltered && _pendingHeader != null)
            {
                _items.Add(_pendingHeader);
                _pendingHeader = null;
            }

            string fullKey = _prefix + key;
            item.BindFavorite(fullKey, _onUnfavorite, _onMoveFavorite);
            _remaining?.Remove(fullKey);
            _items.Add(item);
        }

        internal void AddUnavailable(string key, HeaderVM header)
        {
            if (IsFiltered || FavoritesStorage.Contains(_prefix + key))
                AddControl(key, () => header);
            else
                _items.Add(header);
        }

        // Если патч недоступен или функция была убрана в новой версии,
        // оставляем возможность удалить её из избранного.
        internal void AddMissing()
        {
            if (!_onlyFavorites || _remaining.Count == 0)
                return;

            _pendingHeader = new HeaderVM("Недоступные функции") { IsSectionHeader = true };
            foreach (string fullKey in FavoritesStorage.GetKeys(_prefix, _collectionId))
            {
                if (!_remaining.Contains(fullKey))
                    continue;

                string key = fullKey.Substring(_prefix.Length);
                string name = CheatRegistry.TryGet(key, out CheatDefinition definition)
                    ? definition.Name
                    : key == "Block.SkillLearning" ? "Обучение навыкам" : key;
                AddControl(key, () => new HeaderVM(name + " — недоступно"));
            }
        }
    }
}
