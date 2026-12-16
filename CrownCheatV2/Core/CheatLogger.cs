using System;
using System.IO;
using System.Text;
using TaleWorlds.Library;

namespace CrownCheatV2.Core
{
    internal static class CheatLogger
    {
        private static readonly object SyncRoot = new object();

        private static string LogPath
        {
            get
            {
                return Path.Combine(
                    BasePath.Name,
                    "Modules",
                    "CrownCheatV2",
                    "CrownCheatV2_Log.txt");
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Warning(string message)
        {
            Write("WARNING", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        public static void Error(string message, Exception exception)
        {
            Write(
                "ERROR",
                message + Environment.NewLine + exception);
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (SyncRoot)
                {
                    string path = LogPath;
                    string directory = Path.GetDirectoryName(path);

                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    string line =
                        "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " +
                        "[" + level + "] " +
                        message +
                        Environment.NewLine;

                    File.AppendAllText(
                        path,
                        line,
                        Encoding.UTF8);
                }
            }
            catch
            {
                // Ошибка записи журнала не должна
                // приводить к вылету игры.
            }
        }
    }
}