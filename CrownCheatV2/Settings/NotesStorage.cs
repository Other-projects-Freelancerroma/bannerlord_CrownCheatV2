using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using TaleWorlds.CampaignSystem;

namespace CrownCheatV2.Settings
{
    internal static class NotesStorage
    {
        private const string Header = "CrownCheatNotesV1";
        internal const int MaxNotes = 200;
        internal const int MaxLines = 500;
        // Общий предел сохраняет прежний максимальный объём, но
        // длинный абзац теперь не ограничен длиной одного старого поля.
        internal const int MaxBodyLength = 500499;
        internal const int MaxTitleLength = 80;

        internal sealed class Note
        {
            internal string Id = Guid.NewGuid().ToString("N");
            internal string Title = "Новая заметка";
            internal string Body = "";
        }

        internal sealed class Journal
        {
            internal readonly List<Note> Notes = new List<Note>();
            internal string SelectedId = "";
        }

        internal static string GetPath(Campaign campaign)
        {
            if (campaign == null || string.IsNullOrWhiteSpace(campaign.UniqueGameId))
                throw new InvalidOperationException("Кампания ещё не загружена.");

            string key;
            using (SHA256 sha = SHA256.Create())
            {
                key = BitConverter.ToString(sha.ComputeHash(
                    Encoding.UTF8.GetBytes(campaign.UniqueGameId))).Replace("-", "");
            }

            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrWhiteSpace(documents))
                throw new DirectoryNotFoundException("Папка документов недоступна.");
            return Path.Combine(documents, "Mount and Blade II Bannerlord",
                "Configs", "CrownCheatV2", "Notes", key + ".txt");
        }

        internal static Journal Load(string path)
        {
            string[] rows;
            try
            {
                rows = File.ReadAllLines(path, new UTF8Encoding(false, true));
            }
            catch (FileNotFoundException)
            {
                return new Journal();
            }
            catch (DirectoryNotFoundException)
            {
                return new Journal();
            }

            if (rows.Length < 2 || rows[0] != Header ||
                !rows[1].StartsWith("selected\t", StringComparison.Ordinal))
                throw new InvalidDataException("Неизвестный формат заметок.");

            var result = new Journal { SelectedId = rows[1].Substring(9) };
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 2; i < rows.Length; i++)
            {
                string[] fields = rows[i].Split('\t');
                if (fields.Length != 4 || fields[0] != "note" ||
                    !Guid.TryParseExact(fields[1], "N", out _) ||
                    !ids.Add(fields[1]) || result.Notes.Count >= MaxNotes)
                    throw new InvalidDataException("Файл заметок повреждён.");

                var note = new Note
                {
                    Id = fields[1],
                    Title = Decode(fields[2]),
                    Body = Decode(fields[3])
                };
                if (note.Title.Length > MaxTitleLength ||
                    note.Title.IndexOfAny(new[] { '\r', '\n' }) >= 0 ||
                    !IsValidBody(note.Body))
                    throw new InvalidDataException("Недопустимый размер заметки.");

                result.Notes.Add(note);
            }
            return result;
        }

        internal static bool IsValidBody(string body)
        {
            if (body == null || body.Length > MaxBodyLength)
                return false;

            int lines = 1;
            foreach (char c in body)
            {
                if (c == '\r' || (c == '\n' && ++lines > MaxLines))
                    return false;
            }
            return true;
        }

        internal static void Save(string path, Journal journal)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, new UTF8Encoding(false, true)))
                {
                    writer.WriteLine(Header);
                    writer.WriteLine("selected\t" + journal.SelectedId);
                    foreach (Note note in journal.Notes)
                        writer.WriteLine("note\t" + note.Id + "\t" +
                            Encode(note.Title) + "\t" + Encode(note.Body));
                    writer.Flush();
                    stream.Flush(true);
                }

                // Не удаляем прежнюю версию до завершения записи.
                if (File.Exists(path))
                    File.Replace(temp, path, null);
                else
                    File.Move(temp, path);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); }
                catch { }
            }
        }

        private static string Encode(string value) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? ""));

        private static string Decode(string value) =>
            new UTF8Encoding(false, true).GetString(Convert.FromBase64String(value));
    }
}
