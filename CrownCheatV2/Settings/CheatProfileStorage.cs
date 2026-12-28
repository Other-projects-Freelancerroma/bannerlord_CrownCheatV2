using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Collections.Generic;

namespace CrownCheatV2.Settings
{
    internal static class CheatProfileStorage
    {
        internal const int MaximumNameLength = 40;

        internal static readonly StringComparer NameComparer =
            StringComparer.OrdinalIgnoreCase;

        // ==========================================
        // ПУТЬ К ФАЙЛУ КОНФИГУРАЦИЙ
        // ==========================================

        private static string ProfilePath =>
            Path.Combine(
                Path.GetDirectoryName(
                    SettingsStorage.ConfigPath),
                "CrownCheatV2_Profiles.xml");

        // ==========================================
        // ПРОВЕРКА НАЗВАНИЯ
        // ==========================================

        internal static string NormalizeName(
            string name)
        {
            name = (name ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Введите название конфигурации.");
            }

            if (name.Length > MaximumNameLength)
            {
                throw new ArgumentException(
                    "Название слишком длинное.");
            }

            if (name.Any(char.IsControl))
            {
                throw new ArgumentException(
                    "Название содержит недопустимые символы.");
            }

            XmlConvert.VerifyXmlChars(name);

            return name;
        }

        // ==========================================
        // ЗАГРУЗКА ВСЕХ КОНФИГУРАЦИЙ
        // ==========================================

        internal static Dictionary<
            string,
            Dictionary<string, string>> LoadAll()
        {
            var result =
                new Dictionary<
                    string,
                    Dictionary<string, string>>(
                        NameComparer);

            if (!File.Exists(ProfilePath))
                return result;

            XDocument document;

            var readerSettings =
                new XmlReaderSettings
                {
                    DtdProcessing =
                        DtdProcessing.Prohibit,

                    XmlResolver = null
                };

            using (XmlReader reader =
                XmlReader.Create(
                    ProfilePath,
                    readerSettings))
            {
                document =
                    XDocument.Load(reader);
            }

            XElement root = document.Root;

            if (root == null ||
                root.Name != "Profiles" ||
                (string)root.Attribute("Version") != "1")
            {
                throw new InvalidDataException(
                    "Неизвестный формат конфигураций.");
            }

            foreach (XElement profile in root.Elements())
            {
                if (profile.Name != "Profile")
                {
                    throw new InvalidDataException(
                        "Повреждён файл конфигураций.");
                }

                string name = NormalizeName(
                    (string)profile.Attribute("Name"));

                if (result.ContainsKey(name))
                {
                    throw new InvalidDataException(
                        "Обнаружены повторяющиеся конфигурации.");
                }

                // Недостающие настройки получают
                // ванильные значения.

                var configuration =
                    CheatRegistry.CreateDefaults();

                var usedKeys =
                    new HashSet<string>(
                        StringComparer.Ordinal);

                var dailyGoldSettings = new Dictionary<string, string>(
                    StringComparer.Ordinal);

                foreach (XElement setting in profile.Elements())
                {
                    if (setting.Name != "Setting")
                    {
                        throw new InvalidDataException(
                            "Повреждена конфигурация.");
                    }

                    string key =
                        (string)setting.Attribute("Key");

                    string value =
                        (string)setting.Attribute("Value");

                    if (string.IsNullOrEmpty(key) ||
                        value == null ||
                        !usedKeys.Add(key))
                    {
                        throw new InvalidDataException(
                            "Некорректная настройка конфигурации.");
                    }

                    // Сначала запоминаем исходные параметры дохода:
                    // старая галочка не входит в новый реестр.
                    if (key == CheatKeys.CatalogDailyGoldEnabled ||
                        key == CheatKeys.CatalogDailyGoldAmount ||
                        key == CheatKeys.CatalogDailyGoldPerDay)
                    {
                        dailyGoldSettings[key] = value;
                    }

                    // Устаревшие параметры игнорируем.

                    if (!CheatRegistry.TryGet(
                            key,
                            out CheatDefinition definition))
                    {
                        continue;
                    }

                    configuration[key] =
                        definition.Normalize(value);
                }

                if (CheatRegistry.TryMigrateLegacyDailyGold(
                        dailyGoldSettings,
                        out string migratedDailyGold))
                {
                    configuration[CheatKeys.CatalogDailyGoldPerDay] =
                        migratedDailyGold;
                }

                result.Add(
                    name,
                    configuration);
            }

            return result;
        }

        // ==========================================
        // ОПРЕДЕЛЕНИЕ ТЕКУЩЕЙ КОНФИГУРАЦИИ
        // ==========================================

        internal static string GetCurrentConfigurationName()
        {
            var current =
                CheatSettings.GetSnapshot();

            var profiles =
                LoadAll();

            var matchingNames =
                new List<string>();

            foreach (var profile in profiles)
            {
                bool matches = true;

                foreach (CheatDefinition definition
                         in CheatRegistry.All)
                {
                    string currentValue =
                        GetComparableValue(
                            definition,
                            current);

                    string profileValue =
                        GetComparableValue(
                            definition,
                            profile.Value);

                    if (currentValue != profileValue)
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                {
                    matchingNames.Add(
                        profile.Key);
                }
            }

            // Найдена сохранённая конфигурация
            // с такими же настройками.

            if (matchingNames.Count > 0)
            {
                matchingNames.Sort(
                    NameComparer);

                if (matchingNames.Count == 1)
                {
                    return matchingNames[0];
                }

                return matchingNames[0] +
                       " (+" +
                       (matchingNames.Count - 1) +
                       ")";
            }

            // Проверяем наличие активных читов.

            foreach (CheatDefinition definition
                     in CheatRegistry.All)
            {
                if (definition.IsActive())
                {
                    return "Изменённая";
                }
            }

            return "Без читов";
        }

        // ==========================================
        // ЗНАЧЕНИЕ ДЛЯ СРАВНЕНИЯ КОНФИГУРАЦИЙ
        // ==========================================

        private static string GetComparableValue(
            CheatDefinition definition,
            IDictionary<string, string> configuration)
        {
            string value;

            if (!configuration.TryGetValue(
                    definition.Key,
                    out value))
            {
                value =
                    definition.GetDefaultValue();
            }

            value =
                definition.Normalize(value);

            // Учитываем ползунки, у которых
            // несколько нейтральных значений.

            if (definition.IsSlider)
            {
                int number = int.Parse(
                    value,
                    System.Globalization
                        .CultureInfo.InvariantCulture);

                if (number <=
                    definition.InactiveMaxValue)
                {
                    return definition.GetDefaultValue();
                }
            }

            return value;
        }

        // ==========================================
        // СОХРАНЕНИЕ ВСЕХ КОНФИГУРАЦИЙ
        // ==========================================

        internal static void SaveAll(
            Dictionary<
                string,
                Dictionary<string, string>> profiles)
        {
            XElement root =
                new XElement(
                    "Profiles",
                    new XAttribute("Version", "1"));

            foreach (var profile in profiles.OrderBy(
                pair => pair.Key,
                NameComparer))
            {
                string name =
                    NormalizeName(profile.Key);

                XElement profileElement =
                    new XElement(
                        "Profile",
                        new XAttribute("Name", name));

                foreach (CheatDefinition definition
                         in CheatRegistry.All)
                {
                    string value;

                    if (!profile.Value.TryGetValue(
                            definition.Key,
                            out value))
                    {
                        value =
                            definition.GetDefaultValue();
                    }

                    profileElement.Add(
                        new XElement(
                            "Setting",
                            new XAttribute(
                                "Key",
                                definition.Key),
                            new XAttribute(
                                "Value",
                                definition.Normalize(value))));
                }

                root.Add(profileElement);
            }

            XDocument document =
                new XDocument(
                    new XDeclaration(
                        "1.0",
                        "utf-8",
                        null),
                    root);

            string path = ProfilePath;

            string directory =
                Path.GetDirectoryName(path);

            Directory.CreateDirectory(directory);

            string tempPath = path + ".tmp";

            try
            {
                document.Save(tempPath);

                if (File.Exists(path))
                {
                    File.Replace(
                        tempPath,
                        path,
                        null);
                }
                else
                {
                    File.Move(
                        tempPath,
                        path);
                }
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}