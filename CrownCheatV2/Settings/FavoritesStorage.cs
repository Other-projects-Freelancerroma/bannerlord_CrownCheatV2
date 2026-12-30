using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using CrownCheatV2.Core;
using CrownCheatV2.UI.ViewModels;
using TaleWorlds.Library;

namespace CrownCheatV2.Settings
{
    // Один атомарно записываемый локальный файл, отдельно от сохранений.
    internal static class FavoritesStorage
    {
        internal const int MaxCollectionNameLength = 24;
        internal sealed class Collection
        {
            internal Collection(string id, string name) { Id = id; Name = name; }
            internal string Id { get; }
            internal string Name { get; }
        }

        private static HashSet<string> _keys;
        private static List<Collection> _collections;
        private static Dictionary<string, string> _memberships;

        private static string PathName => Path.Combine(
            Path.GetDirectoryName(SettingsStorage.ConfigPath),
            "CrownCheatV2_Favorites.txt");

        private static string Encode(string value) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(value));

        private static string Decode(string value) =>
            Encoding.UTF8.GetString(Convert.FromBase64String(value));

        private static bool EnsureLoaded()
        {
            if (_keys != null)
                return true;

            try
            {
                string[] lines;
                try { lines = File.ReadAllLines(PathName); }
                catch (FileNotFoundException) { lines = new string[0]; }
                catch (DirectoryNotFoundException) { lines = new string[0]; }

                var keys = new HashSet<string>(StringComparer.Ordinal);
                var collections = new List<Collection>();
                var memberships = new Dictionary<string, string>(StringComparer.Ordinal);

                foreach (string raw in lines)
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;

                    if (line.StartsWith("@collection|", StringComparison.Ordinal))
                    {
                        string[] parts = line.Split('|');
                        if (parts.Length != 3 || !Guid.TryParseExact(parts[1], "N", out _) ||
                            collections.Any(c => c.Id == parts[1]))
                            throw new FormatException("Некорректная запись коллекции.");
                        string name = Decode(parts[2]);
                        if (!ValidName(name, collections, null))
                            throw new FormatException("Некорректное название коллекции.");
                        collections.Add(new Collection(parts[1], name));
                    }
                    else if (line.StartsWith("@member|", StringComparison.Ordinal))
                    {
                        string[] parts = line.Split('|');
                        if (parts.Length != 3 || !Guid.TryParseExact(parts[1], "N", out _))
                            throw new FormatException("Некорректная запись избранного.");
                        memberships[Decode(parts[2])] = parts[1];
                    }
                    else
                    {
                        // Старый формат: один полный ключ чита на строку.
                        keys.Add(line);
                    }
                }

                string catalog = CheatTabId.Catalog + ":";
                MigrateKey(keys, memberships, catalog + CheatKeys.CatalogDailyGoldEnabled,
                    catalog + CheatKeys.CatalogDailyGoldPerDay);
                MigrateKey(keys, memberships, catalog + CheatKeys.CatalogDailyGoldAmount,
                    catalog + CheatKeys.CatalogDailyGoldPerDay);
                string smithing = CheatTabId.Smithing + ":";
                MigrateKey(keys, memberships, smithing + "Block.SmithingUnlock",
                    smithing + CheatKeys.SmithingAllPartsAvailable);

                // Удалённые читы не должны оставаться в избранном.
                // Остальные ключи и пользовательские коллекции сохраняем.
                keys.Remove(CheatTabId.Battle + ":Player_RangedReloadSpeed");
                keys.Remove(CheatTabId.Naval + ":Naval_ShipWeaponReloadSpeed");
                keys.Remove(CheatTabId.Naval + ":Naval_ShipSailHandling");

                foreach (string key in memberships.Keys.ToArray())
                    if (!keys.Contains(key) || !collections.Any(c => c.Id == memberships[key]))
                        memberships.Remove(key);

                _collections = collections;
                _memberships = memberships;
                _keys = keys;
                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Не удалось загрузить избранное.", ex);
                return false;
            }
        }

        private static void MigrateKey(HashSet<string> keys,
            Dictionary<string, string> memberships, string oldKey, string newKey)
        {
            if (keys.Remove(oldKey))
            {
                keys.Add(newKey);
                if (!memberships.ContainsKey(newKey) &&
                    memberships.TryGetValue(oldKey, out string group))
                    memberships[newKey] = group;
            }
            memberships.Remove(oldKey);
        }

        internal static bool Contains(string key) =>
            key != null && EnsureLoaded() && _keys.Contains(key);

        internal static Collection[] GetCollections() =>
            EnsureLoaded() ? _collections.ToArray() : new Collection[0];

        internal static string GetCollectionId(string key)
        {
            if (key != null && EnsureLoaded() &&
                _memberships.TryGetValue(key, out string id))
                return id;
            return null;
        }

        // null = Все, включая элементы из всех пользовательских коллекций.
        internal static string[] GetKeys(string prefix, string collectionId = null)
        {
            if (!EnsureLoaded()) return new string[0];
            return _keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal) &&
                (collectionId == null ||
                    (_memberships.TryGetValue(key, out string id) && id == collectionId)))
                .OrderBy(key => key, StringComparer.Ordinal).ToArray();
        }

        private static bool ValidName(string name, IEnumerable<Collection> collections, string exceptId)
        {
            return !string.IsNullOrWhiteSpace(name) &&
                name == name.Trim() && name.Length <= MaxCollectionNameLength &&
                !name.Any(char.IsControl) &&
                !string.Equals(name, "Все", StringComparison.OrdinalIgnoreCase) &&
                !collections.Any(c => c.Id != exceptId &&
                    string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        internal static bool TryToggle(string key)
        {
            if (string.IsNullOrEmpty(key) || !EnsureLoaded()) return FailLoad();
            var keys = new HashSet<string>(_keys, StringComparer.Ordinal);
            var memberships = new Dictionary<string, string>(_memberships, StringComparer.Ordinal);
            if (!keys.Add(key))
            {
                keys.Remove(key);
                memberships.Remove(key);
            }
            return Save(keys, _collections, memberships);
        }

        internal static bool TryCreate(string name, out string id)
        {
            id = null;
            if (!EnsureLoaded()) return FailLoad();
            name = (name ?? "").Trim();
            if (!ValidName(name, _collections, null)) return InvalidName();
            string newId = Guid.NewGuid().ToString("N");
            var collections = new List<Collection>(_collections)
            {
                new Collection(newId, name)
            };
            if (!Save(_keys, collections, _memberships)) return false;
            id = newId;
            return true;
        }

        internal static bool TryRename(string id, string name)
        {
            if (!EnsureLoaded()) return FailLoad();
            if (!_collections.Any(c => c.Id == id)) return false;
            name = (name ?? "").Trim();
            if (!ValidName(name, _collections, id)) return InvalidName();
            var collections = _collections.Select(c =>
                c.Id == id ? new Collection(id, name) : c).ToList();
            return Save(_keys, collections, _memberships);
        }

        internal static bool TryDelete(string id)
        {
            if (!EnsureLoaded()) return FailLoad();
            if (id == null || !_collections.Any(c => c.Id == id)) return false;
            var collections = _collections.Where(c => c.Id != id).ToList();
            var memberships = new Dictionary<string, string>(_memberships, StringComparer.Ordinal);
            foreach (string key in memberships.Keys.ToArray())
                if (memberships[key] == id) memberships.Remove(key);
            return Save(_keys, collections, memberships);
        }

        internal static bool TryMove(string key, string id)
        {
            if (!EnsureLoaded()) return FailLoad();
            if (key == null || !_keys.Contains(key) ||
                (id != null && !_collections.Any(c => c.Id == id))) return false;
            if (GetCollectionId(key) == id) return true;
            var memberships = new Dictionary<string, string>(_memberships, StringComparer.Ordinal);
            if (id == null) memberships.Remove(key);
            else memberships[key] = id; // один ключ — одна коллекция
            return Save(_keys, _collections, memberships);
        }

        private static bool InvalidName()
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "Укажите уникальное название коллекции (1–24 символа, кроме «Все»).", Colors.Red));
            return false;
        }

        private static bool FailLoad()
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "Избранное не загружено. Проверьте журнал мода.", Colors.Red));
            return false;
        }

        private static bool Save(HashSet<string> keys, List<Collection> collections,
            Dictionary<string, string> memberships)
        {
            string tempPath = null;
            try
            {
                string path = PathName;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllLines(tempPath,
                    keys.OrderBy(k => k, StringComparer.Ordinal)
                        .Concat(collections.Select(c => "@collection|" + c.Id + "|" + Encode(c.Name)))
                        .Concat(memberships.OrderBy(p => p.Key, StringComparer.Ordinal)
                            .Select(p => "@member|" + p.Value + "|" + Encode(p.Key))),
                    Encoding.UTF8);

                if (File.Exists(path)) File.Replace(tempPath, path, null);
                else File.Move(tempPath, path);

                // Обновляем память только после успешной записи.
                _keys = keys;
                _collections = collections;
                _memberships = memberships;
                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Не удалось сохранить избранное.", ex);
                InformationManager.DisplayMessage(new InformationMessage(
                    "Не удалось изменить избранное. Проверьте журнал мода.", Colors.Red));
                return false;
            }
            finally
            {
                if (tempPath != null)
                {
                    try { File.Delete(tempPath); }
                    catch { }
                }
            }
        }
    }
}
