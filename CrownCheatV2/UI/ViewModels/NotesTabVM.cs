using System;
using System.Runtime.CompilerServices;
using CrownCheatV2.Settings;
using CrownCheatV2.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace CrownCheatV2.UI.ViewModels
{
    public sealed class NotesTabVM : ViewModel
    {
        private sealed class Session
        {
            internal string Path;
            internal NotesStorage.Journal Journal;
            internal bool Dirty;
        }

        // Несохранённые изменения переживают закрытие окна,
        // но не переходят в другую кампанию.
        private static readonly ConditionalWeakTable<Campaign, Session> Sessions =
            new ConditionalWeakTable<Campaign, Session>();

        private readonly Campaign _campaign;
        private Session _session;
        private NotesStorage.Note _selected;
        private bool _confirmDelete;
        private bool _updating;
        private float _saveDelay;
        private string _status = "";

        public NotesTabVM(Campaign campaign)
        {
            _campaign = campaign;
        }

        [DataSourceProperty]
        public MBBindingList<NoteEntryVM> Entries { get; } =
            new MBBindingList<NoteEntryVM>();

        internal string SelectedNoteId => _selected?.Id ?? "";
        internal string NoteBody => _selected?.Body ?? "";

        // Обновление единого текста, без промежуточного списка строк.
        internal bool TrySetBody(string noteId, string body)
        {
            if (_updating || _selected == null || _selected.Id != noteId)
                return false;

            body = body ?? "";
            if (!NotesStorage.IsValidBody(body))
            {
                Status = "Превышен размер заметки. Изменение не внесено.";
                return false;
            }

            if (_selected.Body != body)
            {
                _selected.Body = body;
                MarkDirty();
            }
            return true;
        }

        internal void ReportEditorError(string message, Exception ex)
        {
            Status = message;
            CheatLogger.Error(message, ex);
        }

        [DataSourceProperty]
        public bool IsReady => _session?.Journal != null;

        [DataSourceProperty]
        public bool CanCreate => IsReady &&
            _session.Journal.Notes.Count < NotesStorage.MaxNotes;

        [DataSourceProperty]
        public bool HasNote => _selected != null;

        [DataSourceProperty]
        public bool NoNote => IsReady && !HasNote;

        [DataSourceProperty]
        public bool ShowDelete => HasNote && !_confirmDelete;

        [DataSourceProperty]
        public bool ConfirmDelete => HasNote && _confirmDelete;

        [DataSourceProperty]
        public string Status
        {
            get => _status;
            private set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged(nameof(Status));
            }
        }

        [DataSourceProperty]
        public string NoteTitle
        {
            get => _selected?.Title ?? "";
            set
            {
                if (_updating || _selected == null) return;
                value = (value ?? "").Replace("\r", "").Replace("\n", "");
                if (value.Length > NotesStorage.MaxTitleLength)
                    value = value.Substring(0, NotesStorage.MaxTitleLength);
                if (_selected.Title == value) return;
                _selected.Title = value;
                foreach (NoteEntryVM entry in Entries)
                    if (entry.Note == _selected) entry.RefreshName();
                OnPropertyChanged(nameof(NoteTitle));
                MarkDirty();
            }
        }

        internal void EnsureLoaded()
        {
            if (IsReady) return;
            try
            {
                string path = NotesStorage.GetPath(_campaign);
                Session session = Sessions.GetValue(_campaign, c => new Session());
                if (session.Journal == null)
                {
                    session.Path = path;
                    session.Journal = NotesStorage.Load(path);
                }

                _session = session;
                RebuildEntries();
                NotesStorage.Note note = session.Journal.Notes.Find(
                    n => n.Id == session.Journal.SelectedId);
                if (note == null && session.Journal.Notes.Count > 0)
                    note = session.Journal.Notes[0];
                SelectNote(note);
                if (session.Dirty)
                    Flush();
                else
                    Status = "Изменения сохраняются автоматически.";
            }
            catch (Exception ex)
            {
                _session = null;
                Status = "Не удалось открыть заметки. Файл не изменён.";
                CheatLogger.Error("Загрузка заметок.", ex);
                RefreshState();
            }
        }

        internal void Tick(float dt)
        {
            if (!IsReady || !_session.Dirty || _saveDelay <= 0f) return;
            _saveDelay -= Math.Max(0f, dt);
            if (_saveDelay <= 0f) Flush();
        }

        internal void Flush()
        {
            if (!IsReady || !_session.Dirty) return;
            _saveDelay = 0f;
            try
            {
                NotesStorage.Save(_session.Path, _session.Journal);
                _session.Dirty = false;
                Status = "Заметки сохранены.";
            }
            catch (Exception ex)
            {
                Status = "Ошибка записи. Заметки пока сохранены только в памяти.";
                CheatLogger.Error("Сохранение заметок.", ex);
                InformationManager.DisplayMessage(new InformationMessage(
                    "CrownCheat: не удалось сохранить заметки. Повторите сохранение."));
            }
        }

        private void MarkDirty()
        {
            if (!IsReady) return;
            _session.Dirty = true;
            _saveDelay = 0.75f;
            Status = "Сохранение...";
        }

        public void ExecuteSave() => Flush();

        public void ExecuteCreate()
        {
            if (!CanCreate) return;
            var note = new NotesStorage.Note();
            _session.Journal.Notes.Add(note);
            Entries.Add(new NoteEntryVM(note, SelectNote));
            SelectNote(note);
            MarkDirty();
        }

        public void ExecuteDelete()
        {
            if (!HasNote) return;
            _confirmDelete = true;
            RefreshState();
        }

        public void ExecuteCancelDelete()
        {
            _confirmDelete = false;
            RefreshState();
        }

        public void ExecuteConfirmDelete()
        {
            if (!ConfirmDelete) return;
            int index = _session.Journal.Notes.IndexOf(_selected);
            _session.Journal.Notes.RemoveAt(index);
            RebuildEntries();
            SelectNote(_session.Journal.Notes.Count == 0 ? null :
                _session.Journal.Notes[Math.Min(index, _session.Journal.Notes.Count - 1)]);
            MarkDirty();
            Flush();
        }

        private void RebuildEntries()
        {
            Entries.Clear();
            foreach (NotesStorage.Note note in _session.Journal.Notes)
                Entries.Add(new NoteEntryVM(note, SelectNote));
        }

        private void SelectNote(NotesStorage.Note note)
        {
            if (!IsReady || (note != null && !_session.Journal.Notes.Contains(note)))
                return;

            _updating = true;
            try
            {
                _selected = note;
                _confirmDelete = false;
                foreach (NoteEntryVM entry in Entries)
                    entry.SetSelected(entry.Note == note);

                OnPropertyChanged(nameof(NoteTitle));
                RefreshState();
            }
            finally { _updating = false; }

            string id = note?.Id ?? "";
            if (_session.Journal.SelectedId != id)
            {
                _session.Journal.SelectedId = id;
                MarkDirty();
            }
        }

        private void RefreshState()
        {
            OnPropertyChanged(nameof(IsReady));
            OnPropertyChanged(nameof(CanCreate));
            OnPropertyChanged(nameof(HasNote));
            OnPropertyChanged(nameof(NoNote));
            OnPropertyChanged(nameof(ShowDelete));
            OnPropertyChanged(nameof(ConfirmDelete));
        }
    }

    public sealed class NoteEntryVM : ViewModel
    {
        private readonly Action<NotesStorage.Note> _select;
        private bool _selected;

        internal NotesStorage.Note Note { get; }

        internal NoteEntryVM(NotesStorage.Note note, Action<NotesStorage.Note> select)
        {
            Note = note;
            _select = select;
        }

        [DataSourceProperty]
        public string Name => string.IsNullOrWhiteSpace(Note.Title)
            ? "Без названия" : Note.Title.Length > 20
                ? Note.Title.Substring(0, 20) + "…" : Note.Title;

        [DataSourceProperty]
        public bool IsSelected
        {
            get => _selected;
            set => SetSelected(value);
        }

        internal void SetSelected(bool value)
        {
            if (_selected == value) return;
            _selected = value;
            OnPropertyChanged(nameof(IsSelected));
        }

        internal void RefreshName() => OnPropertyChanged(nameof(Name));

        public void ExecuteSelect() => _select(Note);
    }

}
