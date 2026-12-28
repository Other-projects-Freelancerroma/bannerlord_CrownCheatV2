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
    // Отдельно от читов, профилей и сохранений кампании.
    internal static class FavoritesStorage
    {
        private static HashSet<string> _keys;

        private static string PathName => Path.Combine(
            Path.GetDirectoryName(SettingsStorage.ConfigPath),
            "CrownCheatV2_Favorites.txt");

        private static bool EnsureLoaded()
        {
            if (_keys != null)
                return true;

            try
            {
                _keys = new HashSet<string>(File.ReadAllLines(PathName)
                    .Select(line => line.Trim())
                    .Where(line => line.Length > 0), StringComparer.Ordinal);

                // Переносим обе прежние звёздочки на единственный
                // действующий ключ суммы дохода.
                string prefix = CheatTabId.Catalog + ":";
                bool oldEnabled = _keys.Remove(
                    prefix + CheatKeys.CatalogDailyGoldEnabled);
                bool oldAmount = _keys.Remove(
                    prefix + CheatKeys.CatalogDailyGoldAmount);

                if (oldEnabled || oldAmount)
                    _keys.Add(prefix + CheatKeys.CatalogDailyGoldPerDay);

                // Переносим звёздочку старой кнопки на обратимую галочку.
                string smithingPrefix = CheatTabId.Smithing + ":";
                if (_keys.Remove(smithingPrefix + "Block.SmithingUnlock"))
                    _keys.Add(smithingPrefix + CheatKeys.SmithingAllPartsAvailable);

                return true;
            }
            catch (FileNotFoundException)
            {
                _keys = new HashSet<string>(StringComparer.Ordinal);
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                _keys = new HashSet<string>(StringComparer.Ordinal);
                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Не удалось загрузить избранное.", ex);
                return false;
            }
        }

        internal static bool Contains(string key) =>
            key != null && EnsureLoaded() && _keys.Contains(key);

        internal static string[] GetKeys(string prefix)
        {
            if (!EnsureLoaded())
                return new string[0];

            return _keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(key => key, StringComparer.Ordinal).ToArray();
        }

        internal static bool TryToggle(string key)
        {
            string tempPath = null;
            try
            {
                if (!EnsureLoaded())
                    throw new IOException("Список избранного не был загружен.");

                var updated = new HashSet<string>(_keys, StringComparer.Ordinal);
                if (!updated.Add(key))
                    updated.Remove(key);

                string path = PathName;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.WriteAllLines(tempPath,
                    updated.OrderBy(value => value, StringComparer.Ordinal),
                    Encoding.UTF8);

                if (File.Exists(path))
                    File.Replace(tempPath, path, null);
                else
                    File.Move(tempPath, path);

                _keys = updated;
                return true;
            }
            catch (Exception ex)
            {
                CheatLogger.Error("Не удалось сохранить избранное.", ex);
                InformationManager.DisplayMessage(new InformationMessage(
                    "Не удалось изменить избранное. Проверьте журнал мода.",
                    Colors.Red));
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
