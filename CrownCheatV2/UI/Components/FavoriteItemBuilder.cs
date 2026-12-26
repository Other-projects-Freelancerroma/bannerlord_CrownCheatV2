using System;
using System.Collections.Generic;
using CrownCheatV2.Settings;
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
        private readonly HashSet<string> _remaining;
        private HeaderVM _pendingHeader;

        internal FavoriteItemBuilder(CheatTabId tab,
            MBBindingList<ItemVM> items, bool onlyFavorites,
            Action<ItemVM> onUnfavorite)
        {
            _items = items;
            _prefix = tab + ":";
            _onlyFavorites = onlyFavorites;
            _onUnfavorite = onUnfavorite;
            if (onlyFavorites)
                _remaining = new HashSet<string>(
                    FavoritesStorage.GetKeys(_prefix), StringComparer.Ordinal);
        }

        internal bool Wants(string key) =>
            !_onlyFavorites || _remaining.Contains(_prefix + key);

        internal void Add(HeaderVM header)
        {
            if (_onlyFavorites)
                _pendingHeader = header;
            else
                _items.Add(header);
        }

        internal void AddUnavailableHeader(HeaderVM header)
        {
            if (!_onlyFavorites)
                _items.Add(header);
        }

        internal void AddControl(string key, Func<ItemVM> factory)
        {
            if (!Wants(key))
                return;

            ItemVM item = factory();
            if (item == null)
                return;

            if (_onlyFavorites && _pendingHeader != null)
            {
                _items.Add(_pendingHeader);
                _pendingHeader = null;
            }

            string fullKey = _prefix + key;
            item.BindFavorite(fullKey, _onUnfavorite);
            _remaining?.Remove(fullKey);
            _items.Add(item);
        }

        internal void AddUnavailable(string key, HeaderVM header)
        {
            if (_onlyFavorites || FavoritesStorage.Contains(_prefix + key))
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

            _pendingHeader = new HeaderVM("Недоступные функции");
            foreach (string fullKey in FavoritesStorage.GetKeys(_prefix))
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
