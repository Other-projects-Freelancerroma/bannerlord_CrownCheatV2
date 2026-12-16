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

        public static bool Exists()
        {
            return File.Exists(ConfigPath);
        }

        public static Dictionary<string, string> Load()
        {
            var settings = new Dictionary<string, string>(
                StringComparer.Ordinal);

            if (!Exists())
                return settings;

            foreach (string line in File.ReadAllLines(ConfigPath))
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string trimmed = line.Trim();

                if (trimmed.StartsWith("#"))
                    continue;

                int separator = trimmed.IndexOf('=');

                if (separator <= 0)
                    continue;

                string key = trimmed.Substring(0, separator).Trim();

                string value = trimmed.Substring(
                    separator + 1).Trim();

                settings[key] = value;
            }

            return settings;
        }

        public static void Save(
            Dictionary<string, string> settings)
        {
            string path = ConfigPath;
            string directory = Path.GetDirectoryName(path);
            string tempPath = path + ".tmp";

            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            try
            {
                var lines = settings
                    .OrderBy(
                        pair => pair.Key,
                        StringComparer.Ordinal)
                    .Select(
                        pair => pair.Key + "=" + pair.Value);

                File.WriteAllLines(
                    tempPath,
                    lines,
                    Encoding.UTF8);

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