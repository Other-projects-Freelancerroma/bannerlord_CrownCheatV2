using System;
using System.IO;
using System.Text;

using TaleWorlds.Library;

namespace CrownCheatV2.Core
{
    internal static class CheatLogger
    {
        private static readonly object SyncRoot =
            new object();

        // ==========================================
        // ОГРАНИЧЕНИЯ ЖУРНАЛА
        // ==========================================

        private const long MaximumLogSize =
            5L * 1024L * 1024L;

        private const int MaximumMessageLength =
            64 * 1024;

        // ==========================================
        // ПУТИ К ЖУРНАЛАМ
        // ==========================================

        private static string LogDirectory
        {
            get
            {
                return Path.Combine(
                    BasePath.Name,
                    "Modules",
                    "CrownCheatV2");
            }
        }

        private static string LogPath
        {
            get
            {
                return Path.Combine(
                    LogDirectory,
                    "CrownCheatV2_Log.txt");
            }
        }

        private static string PreviousLogPath
        {
            get
            {
                return Path.Combine(
                    LogDirectory,
                    "CrownCheatV2_Log.previous.txt");
            }
        }

        // ==========================================
        // ИНФОРМАЦИЯ
        // ==========================================

        public static void Info(
            string message)
        {
            Write(
                "INFO",
                message);
        }

        // ==========================================
        // ПРЕДУПРЕЖДЕНИЯ
        // ==========================================

        public static void Warning(
            string message)
        {
            Write(
                "WARNING",
                message);
        }

        // ==========================================
        // ОШИБКИ
        // ==========================================

        public static void Error(
            string message)
        {
            Write(
                "ERROR",
                message);
        }

        public static void Error(
            string message,
            Exception exception)
        {
            Write(
                "ERROR",
                message +
                Environment.NewLine +
                exception);
        }

        // ==========================================
        // ЗАПИСЬ В ЖУРНАЛ
        // ==========================================

        private static void Write(
            string level,
            string message)
        {
            try
            {
                lock (SyncRoot)
                {
                    string directory =
                        LogDirectory;

                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(
                            directory);
                    }

                    message =
                        LimitMessageLength(message);

                    string line =
                        "[" +
                        DateTime.Now.ToString(
                            "yyyy-MM-dd HH:mm:ss") +
                        "] [" +
                        level +
                        "] " +
                        message +
                        Environment.NewLine;

                    string path =
                        LogPath;

                    // Учитываем размер новой записи,
                    // а не только текущий размер файла.

                    int lineSize =
                        Encoding.UTF8.GetByteCount(
                            line);

                    RotateIfNecessary(
                        path,
                        lineSize);

                    File.AppendAllText(
                        path,
                        line,
                        Encoding.UTF8);
                }
            }
            catch
            {
                // Ошибка записи или ротации журнала
                // не должна приводить к вылету игры.
            }
        }

        // ==========================================
        // ОГРАНИЧЕНИЕ РАЗМЕРА ОДНОЙ ЗАПИСИ
        // ==========================================

        private static string LimitMessageLength(
            string message)
        {
            if (message == null)
                return string.Empty;

            if (message.Length <=
                MaximumMessageLength)
            {
                return message;
            }

            return message.Substring(
                       0,
                       MaximumMessageLength) +
                   Environment.NewLine +
                   "[Сообщение сокращено]";
        }

        // ==========================================
        // РОТАЦИЯ ЖУРНАЛА
        // ==========================================

        private static void RotateIfNecessary(
            string path,
            int incomingSize)
        {
            if (!File.Exists(path))
                return;

            FileInfo fileInfo =
                new FileInfo(path);

            long currentSize =
                fileInfo.Length;

            // Если после добавления новой записи
            // размер останется допустимым,
            // продолжаем использовать текущий файл.

            if (currentSize + incomingSize <=
                MaximumLogSize)
            {
                return;
            }

            string previousPath =
                PreviousLogPath;

            // ======================================
            // СОХРАНЕНИЕ ПРЕДЫДУЩЕГО ЖУРНАЛА
            // ======================================

            if (File.Exists(previousPath))
            {
                // Заменяем предыдущий архив
                // текущим журналом.

                File.Replace(
                    path,
                    previousPath,
                    null);
            }
            else
            {
                // При первой ротации просто
                // перемещаем текущий журнал.

                File.Move(
                    path,
                    previousPath);
            }

            // Новый основной журнал будет создан
            // при следующем File.AppendAllText.
        }
    }
}