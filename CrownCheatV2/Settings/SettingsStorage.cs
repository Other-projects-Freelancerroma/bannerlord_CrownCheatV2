using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;

using TaleWorlds.Library;

namespace CrownCheatV2.Settings
{
    internal static class SettingsStorage
    {
        // ==========================================
        // ПУТЬ К ФАЙЛУ НАСТРОЕК
        // ==========================================

        public static string ConfigPath
        {
            get
            {
                return Path.Combine(
                    BasePath.Name,
                    "Modules",
                    "CrownCheatV2",
                    "CrownCheatV2_Settings.txt");
            }
        }

        // ==========================================
        // ЗАГРУЗКА НАСТРОЕК
        // ==========================================

        public static Dictionary<string, string> Load(
            out bool exists)
        {
            Dictionary<string, string> settings =
                new Dictionary<string, string>(
                    StringComparer.Ordinal);

            string[] lines;

            try
            {
                // Читаем файл напрямую.
                //
                // Ошибки доступа не должны
                // восприниматься как отсутствие файла.

                lines =
                    File.ReadAllLines(ConfigPath);

                exists = true;
            }
            catch (FileNotFoundException)
            {
                // Файл действительно отсутствует.

                exists = false;

                return settings;
            }

            // Остальные исключения передаются
            // в CheatSettings.
            //
            // Например:
            // - нет доступа;
            // - файл заблокирован;
            // - каталог недоступен;
            // - ошибка файловой системы.

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string trimmed =
                    line.Trim();

                if (trimmed.StartsWith("#"))
                    continue;

                int separator =
                    trimmed.IndexOf('=');

                if (separator <= 0)
                    continue;

                string key =
                    trimmed.Substring(
                        0,
                        separator).Trim();

                string value =
                    trimmed.Substring(
                        separator + 1).Trim();

                settings[key] = value;
            }

            return settings;
        }

        // ==========================================
        // СОХРАНЕНИЕ НАСТРОЕК
        // ==========================================

        public static void Save(
            Dictionary<string, string> settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(
                    nameof(settings));
            }

            string path =
                ConfigPath;

            string directory =
                Path.GetDirectoryName(path);

            // Уникальное имя временного файла.
            //
            // Остатки предыдущей неудачной записи
            // не мешают следующему сохранению.

            string tempPath =
                path + "." +
                Guid.NewGuid().ToString("N") +
                ".tmp";

            Directory.CreateDirectory(
                directory);

            try
            {
                // Сохраняем прежний формат файла
                // и сортировку настроек.

                var lines = settings
                    .OrderBy(
                        pair => pair.Key,
                        StringComparer.Ordinal)
                    .Select(
                        pair => pair.Key +
                                "=" +
                                pair.Value);

                // Сначала полностью записываем
                // новый временный файл.

                File.WriteAllLines(
                    tempPath,
                    lines,
                    Encoding.UTF8);

                // Только после успешной записи
                // заменяем основной файл.

                if (File.Exists(path))
                {
                    File.Replace(
                        tempPath,
                        path,
                        null);
                }
                else
                {
                    // File.Move не перезаписывает
                    // существующий файл.
                    //
                    // Если File.Exists вернул false
                    // из-за ошибки доступа, исходный
                    // файл не будет уничтожен.

                    File.Move(
                        tempPath,
                        path);
                }
            }
            finally
            {
                // Удаляем исключительно временный
                // файл текущей операции.
                //
                // Ошибка очистки не должна скрывать
                // результат основной записи.

                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Временный файл может остаться,
                    // если файловая система недоступна.
                    //
                    // Следующая запись использует
                    // другое уникальное имя.
                }
            }
        }
    }
}