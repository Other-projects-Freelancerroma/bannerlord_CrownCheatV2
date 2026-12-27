using System;
using System.Collections.Generic;
using System.Text;
using CrownCheatV2.UI.ViewModels;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.TwoDimension;

namespace CrownCheatV2.UI.Widgets
{
    // Один документ, один курсор, одно выделение.
    // Видимые строки — только отрисовка, а не поля ввода.
    internal sealed class NotesEditorWidget : Widget
    {
        private const float Padding = 12f;
        private const float BarWidth = 12f;
        private const int MaxVisibleRows = 32;

        private sealed class VisualLine
        {
            internal int Start, End;
            internal bool HardBreak;
            internal float[] Advances;
            internal float Width => Advances[Advances.Length - 1];
        }

        private sealed class RowView
        {
            internal Widget Selection;
            internal TextWidget Text;
        }

        private static readonly InputKey[] RepeatKeys =
        {
            InputKey.Left, InputKey.Right, InputKey.Up, InputKey.Down,
            InputKey.Home, InputKey.End, InputKey.PageUp, InputKey.PageDown,
            InputKey.BackSpace, InputKey.Delete, InputKey.Enter,
            InputKey.NumpadEnter
        };

        private readonly NotesTabVM _vm;
        private readonly Brush _brush;
        private readonly List<VisualLine> _lines = new List<VisualLine>();
        private readonly List<RowView> _views = new List<RowView>();
        private readonly Dictionary<char, float> _widths = new Dictionary<char, float>();
        private readonly Widget _caret, _track, _thumb;

        private Font _font;
        private string _noteId = "", _body = "";
        private int _caretIndex, _anchor, _top, _visibleRows = 1;
        private int _rowHint = -1;
        private float _fontSize, _lineHeight = 28f, _contentWidth = 100f;
        private float _width, _height, _preferredX = -1f, _scrollGrab;
        private float _blink, _dragDelay;
        private bool _ready, _layoutDirty = true, _paintDirty = true;
        private bool _ensureCaret, _selectDragging, _scrollDragging, _failed;
        private bool _repeating;
        private InputKey _repeatKey;
        private int _repeatAt;

        internal static void EnsureKnownToGauntlet()
        {
            // Обычно класс уже зарегистрирован при загрузке модуля.
            // Если реестр типов был создан раньше, используем штатное обновление.
            try
            {
                if (WidgetInfo.GetWidgetInfo(typeof(NotesEditorWidget)) != null)
                    return;
            }
            catch (KeyNotFoundException) { }

            WidgetInfo.Refresh();
            if (WidgetInfo.GetWidgetInfo(typeof(NotesEditorWidget)) == null)
                throw new InvalidOperationException("Gauntlet не обнаружил редактор заметок.");
        }

        internal NotesEditorWidget(UIContext context, NotesTabVM vm, Brush brush)
            : base(context)
        {
            _vm = vm ?? throw new ArgumentNullException(nameof(vm));
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));

            WidthSizePolicy = SizePolicy.StretchToParent;
            HeightSizePolicy = SizePolicy.StretchToParent;
            HorizontalAlignment = TaleWorlds.GauntletUI.HorizontalAlignment.Left;
            VerticalAlignment = TaleWorlds.GauntletUI.VerticalAlignment.Top;
            ClipContents = true;
            IsFocusable = true;
            DoNotPassEventsToChildren = true;

            // Фиксированный пул видимых строк. Он не растёт вместе с документом.
            for (int i = 0; i < MaxVisibleRows; i++)
            {
                var selection = MakeRect(new Color(0.42f, 0.30f, 0.15f, 0.8f));
                var text = new TextWidget(Context)
                {
                    Brush = _brush,
                    WidthSizePolicy = SizePolicy.Fixed,
                    HeightSizePolicy = SizePolicy.Fixed,
                    HorizontalAlignment = TaleWorlds.GauntletUI.HorizontalAlignment.Left,
                    VerticalAlignment = TaleWorlds.GauntletUI.VerticalAlignment.Top,
                    DoNotAcceptEvents = true,
                    IsVisible = false
                };
                AddChild(selection);
                AddChild(text);
                _views.Add(new RowView { Selection = selection, Text = text });
            }

            _caret = MakeRect(new Color(0.96f, 0.86f, 0.66f, 1f));
            _track = MakeRect(new Color(0.30f, 0.22f, 0.15f, 0.6f));
            _thumb = MakeRect(new Color(0.73f, 0.52f, 0.29f, 0.9f));
            AddChild(_caret);
            AddChild(_track);
            AddChild(_thumb);
        }

        private Widget MakeRect(Color color)
        {
            return new Widget(Context)
            {
                WidthSizePolicy = SizePolicy.Fixed,
                HeightSizePolicy = SizePolicy.Fixed,
                HorizontalAlignment = TaleWorlds.GauntletUI.HorizontalAlignment.Left,
                VerticalAlignment = TaleWorlds.GauntletUI.VerticalAlignment.Top,
                Sprite = Context.SpriteData.GetSprite("BlankWhiteSquare_9"),
                Color = color,
                DoNotAcceptEvents = true,
                IsVisible = false
            };
        }

        private static void Place(Widget widget, float x, float y, float w, float h)
        {
            widget.PositionXOffset = x;
            widget.PositionYOffset = y;
            widget.SuggestedWidth = Math.Max(0f, w);
            widget.SuggestedHeight = Math.Max(0f, h);
        }

        private static int Clamp(int value, int min, int max) =>
            Math.Max(min, Math.Min(max, value));

        private int MaxTop => Math.Max(0, _lines.Count - _visibleRows);
        private int FirstSelected => Math.Min(_anchor, _caretIndex);
        private int LastSelected => Math.Max(_anchor, _caretIndex);

        private static bool Down(InputKey key) => Input.IsKeyDown(key);
        private static bool Pressed(InputKey key) => Input.IsKeyPressed(key);
        private static bool Shift => Down(InputKey.LeftShift) || Down(InputKey.RightShift);
        private static bool Ctrl => Down(InputKey.LeftControl) || Down(InputKey.RightControl);

        private float MouseX => (EventManager.MousePosition.X - GlobalPosition.X) /
            Math.Max(0.001f, _scaleToUse);
        private float MouseY => (EventManager.MousePosition.Y - GlobalPosition.Y) /
            Math.Max(0.001f, _scaleToUse);

        internal void ReleaseFocus()
        {
            if (EventManager.FocusedWidget == this)
                EventManager.ClearFocus();
            _selectDragging = _scrollDragging = _repeating = false;
        }

        private void Fail(Exception ex)
        {
            if (_failed) return;
            _failed = true;
            ReleaseFocus();
            _vm.ReportEditorError("Ошибка редактора заметок. Сохранённый текст не изменён.", ex);
            IsDisabled = true;
        }

        private void SyncDocument()
        {
            string id = _vm.SelectedNoteId;
            string body = _vm.NoteBody;
            if (id == _noteId && string.Equals(body, _body, StringComparison.Ordinal))
                return;

            bool changedNote = id != _noteId;
            _noteId = id;
            _body = body;
            if (changedNote)
            {
                _caretIndex = _anchor = _top = 0;
                ReleaseFocus();
            }
            else
            {
                _caretIndex = Clamp(_caretIndex, 0, _body.Length);
                _anchor = Clamp(_anchor, 0, _body.Length);
            }

            _rowHint = -1;
            _preferredX = -1f;
            _layoutDirty = _paintDirty = true;
        }

        private void UpdateGeometry()
        {
            float scale = Math.Max(0.001f, _scaleToUse);
            float width = Size.X / scale;
            float height = Size.Y / scale;
            if (width < 50f || height < 30f)
            {
                _ready = false;
                return;
            }

            var baseFont = _brush.Font ?? Context.FontFactory.DefaultFont;
            var font = Context.FontFactory.GetMappedFontForLocalization(baseFont.Name) ?? baseFont;
            float fontSize = Math.Max(12f, _brush.FontSize);
            if (!ReferenceEquals(font, _font) || Math.Abs(fontSize - _fontSize) > 0.01f)
            {
                _font = font;
                _fontSize = fontSize;
                _widths.Clear();
                _lineHeight = Math.Max(26f, font.LineHeight * fontSize /
                    Math.Max(1f, font.Size) + 7f);
                _layoutDirty = _paintDirty = true;
            }

            if (Math.Abs(width - _width) > 0.5f || Math.Abs(height - _height) > 0.5f)
            {
                _width = width;
                _height = height;
                _contentWidth = Math.Max(1f, width - Padding * 2f - BarWidth);
                _visibleRows = Clamp((int)((height - 2f * Padding) / _lineHeight), 1, MaxVisibleRows);
                _layoutDirty = _paintDirty = true;
            }
            _ready = true;
        }

        private float CharWidth(char c)
        {
            if (_widths.TryGetValue(c, out float value))
                return value;

            var font = _font;
            if (!font.Characters.ContainsKey((int)c))
                font = Context.FontFactory.GetUsableFontForCharacter((int)c) ?? font;

            // Штатный Text добавляет горизонтальный отступ 0.5 к метрике символа.
            value = font.GetCharacterWidth(c == '\t' ? ' ' : c, 0.5f) *
                _fontSize / Math.Max(1f, font.Size);

            if (c == '\t') value *= 4f;
            if (value <= 0f) value = _fontSize * 0.5f;
            _widths[c] = value;
            return value;
        }

        private int Next(int index)
        {
            if (index >= _body.Length) return _body.Length;
            return index + (index + 1 < _body.Length &&
                char.IsSurrogatePair(_body, index) ? 2 : 1);
        }

        private int Previous(int index)
        {
            if (index <= 0) return 0;
            return index - (index >= 2 && char.IsSurrogatePair(_body, index - 2) ? 2 : 1);
        }

        private float WidthAt(int index, int end)
        {
            float width = 0f;
            for (int i = index; i < end; i++) width += CharWidth(_body[i]);
            return width;
        }

        private void AddLine(int start, int end, bool hardBreak)
        {
            var advances = new float[end - start + 1];
            for (int i = start; i < end; i++)
                advances[i - start + 1] = advances[i - start] + CharWidth(_body[i]);

            _lines.Add(new VisualLine
            {
                Start = start,
                End = end,
                HardBreak = hardBreak,
                Advances = advances
            });
        }

        private void Reflow()
        {
            if (!_layoutDirty || !_ready) return;
            _lines.Clear();
            int start = 0;
            int i = 0;
            int lastSpace = -1;
            float width = 0f;
            while (i < _body.Length)
            {
                if (_body[i] == '\n')
                {
                    AddLine(start, i, true);
                    start = ++i;
                    lastSpace = -1;
                    width = 0f;
                    continue;
                }

                int next = Next(i);
                float addition = WidthAt(i, next);
                if (width + addition > _contentWidth - 5f && i > start)
                {
                    // Предпочитаем переносить слова, но очень длинные слова
                    // всё равно помещаем в поле, не меняя сохранённый текст.
                    int end = lastSpace > start ? lastSpace : i;
                    AddLine(start, end, false);
                    start = i = end;
                    lastSpace = -1;
                    width = 0f;
                    continue;
                }

                width += addition;
                if (char.IsWhiteSpace(_body[i])) lastSpace = next;
                i = next;
            }

            AddLine(start, _body.Length, false);
            _top = Clamp(_top, 0, MaxTop);
            _rowHint = -1;
            _layoutDirty = false;
            _paintDirty = true;
        }

        private int RowFor(int index, int hint = -1)
        {
            if (hint >= 0 && hint < _lines.Count &&
                _lines[hint].Start <= index && index <= _lines[hint].End)
                return hint;

            int low = 0, high = _lines.Count - 1;
            while (low < high)
            {
                int mid = (low + high + 1) / 2;
                if (_lines[mid].Start <= index) low = mid;
                else high = mid - 1;
            }
            return low;
        }

        private float XFor(VisualLine line, int index) =>
            line.Advances[Clamp(index - line.Start, 0, line.Advances.Length - 1)];

        private int IndexAtX(VisualLine line, float x)
        {
            int best = line.Start;
            for (int i = line.Start; i < line.End;)
            {
                int next = Math.Min(line.End, Next(i));
                if (x < (XFor(line, i) + XFor(line, next)) * 0.5f)
                    break;
                best = next;
                i = next;
            }
            return best;
        }

        private int RowAtMouse()
        {
            return Clamp(_top + (int)Math.Floor((MouseY - Padding) / _lineHeight),
                0, _lines.Count - 1);
        }

        private void EnsureCaretVisible()
        {
            if (!_ensureCaret || _lines.Count == 0) return;
            int row = RowFor(_caretIndex, _rowHint);
            if (row < _top) _top = row;
            if (row >= _top + _visibleRows) _top = row - _visibleRows + 1;
            _top = Clamp(_top, 0, MaxTop);
            _ensureCaret = false;
        }

        private void Paint()
        {
            if (!_ready || _lines.Count == 0) return;
            EnsureCaretVisible();

            if (_paintDirty)
            {
                int from = FirstSelected;
                int to = LastSelected;
                for (int i = 0; i < _views.Count; i++)
                {
                    var view = _views[i];
                    int row = _top + i;
                    bool show = i < _visibleRows && row < _lines.Count;
                    view.Text.IsVisible = show;
                    view.Selection.IsVisible = false;
                    if (!show) continue;

                    var line = _lines[row];
                    float y = Padding + i * _lineHeight;
                    // TextWidget рисует обычный текст, не RichText-теги.
                    view.Text.Text = _body.Substring(line.Start, line.End - line.Start)
                        .Replace("\t", "    ");
                    Place(view.Text, Padding, y, _contentWidth + 3f, _lineHeight);

                    bool selectedNewline = line.HardBreak && from <= line.End && to > line.End;
                    if (IsFocused && from < to &&
                        (from < line.End && to > line.Start || selectedNewline))
                    {
                        float x1 = XFor(line, from);
                        float x2 = XFor(line, to) + (selectedNewline ? 7f : 0f);
                        view.Selection.IsVisible = true;
                        Place(view.Selection, Padding + x1, y + 3f,
                            Math.Max(2f, x2 - x1), _lineHeight - 6f);
                    }
                }

                bool showBar = MaxTop > 0;
                _track.IsVisible = _thumb.IsVisible = showBar;
                if (showBar)
                {
                    float height = Math.Max(1f, _height - Padding * 2f);
                    float thumbHeight = ThumbHeight;
                    float thumbY = Padding + (height - thumbHeight) * _top / MaxTop;
                    Place(_track, _width - BarWidth, Padding, 5f, height);
                    Place(_thumb, _width - BarWidth - 1f, thumbY, 8f, thumbHeight);
                }

                int caretRow = RowFor(_caretIndex, _rowHint);
                if (caretRow >= _top && caretRow < _top + _visibleRows)
                    Place(_caret, Padding + XFor(_lines[caretRow], _caretIndex),
                        Padding + (caretRow - _top) * _lineHeight + 4f,
                        2f, _lineHeight - 8f);
                _paintDirty = false;
            }

            int currentRow = RowFor(_caretIndex, _rowHint);
            _caret.IsVisible = IsFocused && _blink < 0.55f &&
                currentRow >= _top && currentRow < _top + _visibleRows;
        }

        private float ThumbHeight => Math.Max(18f,
            (_height - 2f * Padding) * _visibleRows / Math.Max(1, _lines.Count));

        private bool Prepare()
        {
            if (_failed || !IsRecursivelyVisible() || !_vm.HasNote) return false;
            SyncDocument();
            UpdateGeometry();
            Reflow();
            return _ready && _lines.Count > 0;
        }

        protected override void OnUpdate(float dt)
        {
            base.OnUpdate(dt);
            if (_failed) return;
            try
            {
                if (!Prepare())
                {
                    ReleaseFocus();
                    return;
                }
                _blink = (_blink + Math.Max(0f, dt)) % 1f;
                if (_selectDragging || _scrollDragging)
                {
                    if (!Down(InputKey.LeftMouseButton))
                        _selectDragging = _scrollDragging = false;
                    else if (_scrollDragging)
                        ScrollToMouse();
                    else
                    {
                        _dragDelay -= Math.Max(0f, dt);
                        if (_dragDelay <= 0f)
                        {
                            if (MouseY < Padding) Scroll(-1);
                            else if (MouseY > _height - Padding) Scroll(1);
                            _dragDelay = 0.07f;
                        }
                        SelectAtMouse();
                    }
                }
                Paint();
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void Scroll(int delta)
        {
            int top = Clamp(_top + delta, 0, MaxTop);
            if (top != _top)
            {
                _top = top;
                _paintDirty = true;
            }
        }

        private void ScrollToMouse()
        {
            if (MaxTop == 0) return;
            float travel = Math.Max(1f, _height - 2f * Padding - ThumbHeight);
            int top = Clamp((int)Math.Round((MouseY - Padding - _scrollGrab) *
                MaxTop / travel), 0, MaxTop);
            Scroll(top - _top);
        }

        private void SelectAtMouse()
        {
            int row = RowAtMouse();
            int pos = IndexAtX(_lines[row], MouseX - Padding);
            if (_caretIndex == pos && _rowHint == row) return;
            _caretIndex = pos;
            _rowHint = row;
            _preferredX = -1f;
            _blink = 0f;
            _paintDirty = true;
        }

        protected override void OnMousePressed()
        {
            base.OnMousePressed();
            try
            {
                if (!Prepare()) return;
                _repeating = false;
                if (MaxTop > 0 && MouseX >= _width - BarWidth - 4f)
                {
                    float travel = Math.Max(1f, _height - 2f * Padding - ThumbHeight);
                    float thumbY = Padding + travel * _top / MaxTop;
                    _scrollGrab = MouseY >= thumbY && MouseY <= thumbY + ThumbHeight
                        ? MouseY - thumbY : ThumbHeight * 0.5f;
                    _scrollDragging = true;
                    ScrollToMouse();
                    return;
                }
                _selectDragging = true;
                _dragDelay = 0f;
                SelectAtMouse();
                if (!Shift) _anchor = _caretIndex;
                _blink = 0f;
                _paintDirty = true;
            }
            catch (Exception ex) { Fail(ex); }
        }

        protected override void OnMouseReleased(bool isFromInput)
        {
            base.OnMouseReleased(isFromInput);
            _selectDragging = _scrollDragging = false;
        }

        protected override bool OnPreviewMouseScroll()
        {
            return !_failed && IsRecursivelyVisible() && _vm.HasNote && MaxTop > 0;
        }

        protected override void OnMouseScroll()
        {
            base.OnMouseScroll();
            try
            {
                if (!Prepare()) return;
                float delta = EventManager.DeltaMouseScroll;
                if (delta != 0f)
                {
                    _ensureCaret = false;
                    Scroll(delta > 0f ? -3 : 3);
                }
            }
            catch (Exception ex) { Fail(ex); }
        }

        protected override void OnGainFocus()
        {
            base.OnGainFocus();
            _blink = 0f;
            _paintDirty = true;
        }

        protected override void OnLoseFocus()
        {
            base.OnLoseFocus();
            _selectDragging = _scrollDragging = _repeating = false;
            _paintDirty = true;
            _caret.IsVisible = false;
        }

        private void Move(int index, bool extend, int rowHint = -1, bool vertical = false)
        {
            _caretIndex = Clamp(index, 0, _body.Length);
            if (!extend) _anchor = _caretIndex;
            _rowHint = rowHint;
            if (!vertical) _preferredX = -1f;
            _ensureCaret = _paintDirty = true;
            _blink = 0f;
        }

        private int WordLeft(int index)
        {
            while (index > 0 && char.IsWhiteSpace(_body[Previous(index)])) index = Previous(index);
            while (index > 0 && !char.IsWhiteSpace(_body[Previous(index)])) index = Previous(index);
            return index;
        }

        private int WordRight(int index)
        {
            while (index < _body.Length && !char.IsWhiteSpace(_body[index])) index = Next(index);
            while (index < _body.Length && char.IsWhiteSpace(_body[index])) index = Next(index);
            return index;
        }

        private void VerticalMove(int delta)
        {
            int row = RowFor(_caretIndex, _rowHint);
            if (_preferredX < 0f) _preferredX = XFor(_lines[row], _caretIndex);
            int target = Clamp(row + delta, 0, _lines.Count - 1);
            Move(IndexAtX(_lines[target], _preferredX), Shift, target, true);
        }

        private static string CleanInsertion(string text)
        {
            // Сохраняем ровно исходные переводы строк. Убираем лишь
            // управляющие символы, табуляцию разворачиваем в пробелы.
            var result = new StringBuilder();
            text = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\n') result.Append(c);
                else if (c == '\t') result.Append("    ");
                else if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                        result.Append(c).Append(text[++i]);
                }
                else if (!char.IsLowSurrogate(c) && !char.IsControl(c))
                    result.Append(c);
            }
            return result.ToString();
        }

        private bool ReplaceRange(int start, int end, string insertion)
        {
            if (start == end && insertion.Length == 0) return false;
            string updated = _body.Substring(0, start) + insertion + _body.Substring(end);
            if (!_vm.TrySetBody(_noteId, updated)) return false;

            _body = updated;
            _caretIndex = _anchor = start + insertion.Length;
            _rowHint = -1;
            _preferredX = -1f;
            _layoutDirty = _paintDirty = _ensureCaret = true;
            _blink = 0f;
            Reflow();
            return true;
        }

        private void Insert(string value)
        {
            string clean = CleanInsertion(value);
            if (clean.Length != 0) ReplaceRange(FirstSelected, LastSelected, clean);
        }

        private void Delete(bool backspace)
        {
            if (FirstSelected != LastSelected)
                ReplaceRange(FirstSelected, LastSelected, "");
            else if (backspace && _caretIndex > 0)
                ReplaceRange(Ctrl ? WordLeft(_caretIndex) : Previous(_caretIndex), _caretIndex, "");
            else if (!backspace && _caretIndex < _body.Length)
                ReplaceRange(_caretIndex, Ctrl ? WordRight(_caretIndex) : Next(_caretIndex), "");
        }

        private void CopySelection(bool cut)
        {
            if (FirstSelected == LastSelected) return;
            try
            {
                Input.SetClipboardText(_body.Substring(FirstSelected,
                    LastSelected - FirstSelected).Replace("\n", Environment.NewLine));
            }
            catch (Exception ex)
            {
                _vm.ReportEditorError("Не удалось скопировать текст.", ex);
                return;
            }
            if (cut) ReplaceRange(FirstSelected, LastSelected, "");
        }

        private void Paste()
        {
            try { Insert(Input.GetClipboardText()); }
            catch (Exception ex) { _vm.ReportEditorError("Не удалось вставить текст.", ex); }
        }

        private bool HandleShortcut()
        {
            if (!Ctrl || Down(InputKey.LeftAlt) || Down(InputKey.RightAlt)) return false;
            if (Pressed(InputKey.A))
            {
                _anchor = 0;
                Move(_body.Length, true);
            }
            else if (Pressed(InputKey.C)) CopySelection(false);
            else if (Pressed(InputKey.X)) CopySelection(true);
            else if (Pressed(InputKey.V)) Paste();
            else return false;
            return true;
        }

        private bool ReadRepeatKey(out InputKey key)
        {
            int now = Environment.TickCount;
            foreach (InputKey candidate in RepeatKeys)
            {
                if (!Pressed(candidate)) continue;
                _repeating = true;
                _repeatKey = candidate;
                _repeatAt = unchecked(now + 400);
                key = candidate;
                return true;
            }

            key = _repeatKey;
            if (!_repeating || !Down(key))
            {
                _repeating = false;
                return false;
            }

            if (unchecked(now - _repeatAt) < 0) return false;
            _repeatAt = unchecked(now + 45);
            return true;
        }

        private void HandleNavigation(InputKey key)
        {
            int row = RowFor(_caretIndex, _rowHint);
            switch (key)
            {
                case InputKey.Left:
                    Move(!Shift && FirstSelected != LastSelected ? FirstSelected :
                        Ctrl ? WordLeft(_caretIndex) : Previous(_caretIndex), Shift);
                    break;
                case InputKey.Right:
                    Move(!Shift && FirstSelected != LastSelected ? LastSelected :
                        Ctrl ? WordRight(_caretIndex) : Next(_caretIndex), Shift);
                    break;
                case InputKey.Up: VerticalMove(-1); break;
                case InputKey.Down: VerticalMove(1); break;
                case InputKey.PageUp: VerticalMove(-_visibleRows); break;
                case InputKey.PageDown: VerticalMove(_visibleRows); break;
                case InputKey.Home:
                    Move(Ctrl ? 0 : _lines[row].Start, Shift, Ctrl ? -1 : row);
                    break;
                case InputKey.End:
                    Move(Ctrl ? _body.Length : _lines[row].End, Shift, Ctrl ? -1 : row);
                    break;
                case InputKey.Enter:
                case InputKey.NumpadEnter:
                    Insert("\n");
                    break;
                case InputKey.BackSpace: Delete(true); break;
                case InputKey.Delete: Delete(false); break;
            }
        }

        // GauntletLayer.Update передаёт сюда Unicode-коды символов
        // только виджету, которому принадлежит клавиатурный фокус.
        public override void HandleInput(IReadOnlyList<int> lastKeysPressed)
        {
            try
            {
                if (!IsFocused || !Prepare()) return;
                if (HandleShortcut())
                {
                    _repeating = false;
                    return;
                }

                if (ReadRepeatKey(out InputKey key))
                {
                    HandleNavigation(key);
                    return;
                }

                if (Pressed(InputKey.Tab) && !Ctrl)
                {
                    Insert("    ");
                    return;
                }

                if (Ctrl && !Down(InputKey.LeftAlt) && !Down(InputKey.RightAlt))
                    return;

                if (lastKeysPressed == null || lastKeysPressed.Count == 0) return;
                var text = new StringBuilder();
                foreach (int code in lastKeysPressed)
                {
                    // Enter, Tab, Backspace и Delete обработаны отдельно.
                    if (code < 32 || code == 127 || code > 0x10ffff) continue;
                    if (code <= 0xffff) text.Append((char)code);
                    else text.Append(char.ConvertFromUtf32(code));
                }

                if (text.Length != 0)
                {
                    _repeating = false;
                    Insert(text.ToString());
                }
            }
            catch (Exception ex) { Fail(ex); }
        }
    }
}
