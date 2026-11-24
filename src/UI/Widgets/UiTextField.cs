using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Chat;
using T1InvRec.Data.Input;
using T1InvRec.Data.Text;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiTextField : UiElement, IUiFocusTarget {
    private const int PadX = 10;
    private const int PadY = 4;

    private readonly TextEditBuffer _edit = new() { MaxLength = 48 };
    private readonly TextEditPoller _poller = new();
    private bool _dragging;
    private bool _focused;
    private bool _gateChars;
    private float _lastMenuTime = -1f;
    private char _pendingHigh;
    private int _viewLine;
    private bool _prevUp;
    private bool _prevDown;
    private string _wrapText = "";
    private int _wrapWidth = -1;
    private float _wrapScale;
    private List<(int Start, int Length)> _wrapSpans = [(0, 0)];

    public Rectangle Bounds { get; set; }

    public string Text {
        get => _edit.Text;
        set {
            _edit.SetText(value ?? "");
            RefreshSmileySuggestion();
        }
    }

    public string Placeholder { get; set; } = "";

    public float Scale { get; set; } = UiType.Caption;

    public bool Wrap { get; set; }

    public int MinLines { get; set; } = 1;

    public int MaxLines { get; set; } = 5;

    public int MaxLength {
        get => _edit.MaxLength;
        set => _edit.MaxLength = value;
    }

    public bool Focused {
        get => _focused;
        set {
            _focused = value;
            if (!value) {
                Editing = false;
                PointerLocked = false;
                if (ReferenceEquals(TypeTarget, this) && !Hovered) {
                    TypeTarget = null;
                }
            } else if (TypeTarget is not { Hovered: true }) {
                TypeTarget = this;
            }
        }
    }

    public bool Editing { get; private set; }
    public bool PointerLocked { get; private set; }
    public bool Hovered { get; private set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => Editing;
    public bool CaptureVerticalArrows => Editing && (PointerLocked || Wrap);
    public bool CaptureTextEdit => Editing;
    public bool DeferClipboardChords { get; set; }
    public bool HasSelection => _edit.HasSelection;
    public bool CanTypeToEdit => Visible && Focused;
    public static UiTextField? TypeTarget { get; private set; }
    public bool ExpandSmileys { get; set; }
    public string SmileySuggestionSuffix { get; private set; } = "";
    public bool HasSmileySuggestion { get; private set; }
    public event Action<string>? Submitted;

    public void BeginEdit() {
        BeginEdit(gateChars: true);
    }

    public void BeginEdit(bool gateChars) {
        BeginEdit(gateChars, pointerLocked: false);
    }

    public void BeginEdit(bool gateChars, bool pointerLocked) {
        Focused = true;
        Editing = true;
        PointerLocked = pointerLocked;
        _gateChars = gateChars;
        TypeTarget = this;
    }

    public void EndEdit() {
        Editing = false;
        PointerLocked = false;
        _dragging = false;
        _poller.Reset();
    }

    public void AcceptChar(char c) {
        if (c == '\uFFFD') {
            return;
        }

        if (char.IsHighSurrogate(c)) {
            _pendingHigh = c;
            return;
        }

        if (char.IsLowSurrogate(c)) {
            if (char.IsHighSurrogate(_pendingHigh)) {
                TypePair(new string([_pendingHigh, c]));
            }

            _pendingHigh = '\0';
            return;
        }

        _pendingHigh = '\0';
        if (c is '\r' or '\n') {
            var shift = DeviceInput.Keyboard().IsKeyDown(Keys.LeftShift)
                        || DeviceInput.Keyboard().IsKeyDown(Keys.RightShift);
            if (Wrap && shift && Editing) {
                _edit.Insert("\n");
                return;
            }

            if (Editing) {
                Submitted?.Invoke(Text);
            }

            return;
        }

        if (char.IsControl(c) || !IsTypable(c)) {
            return;
        }

        TypePair(c.ToString());
    }

    public void InsertText(string text) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        TypePair(text);
    }

    public void AcceptString(string text) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var i = 0;
        while (i < text.Length) {
            var next = Utf8Text.Advance(text, i);
            var grapheme = text[i..next];
            if (grapheme.Length == 1) {
                AcceptChar(grapheme[0]);
            } else {
                TypePair(grapheme);
            }

            i = next;
        }
    }

    public static bool IsTypable(char c) {
        return c == '\n' || !char.IsControl(c);
    }

    private void TypePair(string text) {
        if (!Editing) {
            if (!CanTypeToEdit) {
                return;
            }

            BeginEdit(gateChars: false);
        } else if (_gateChars) {
            return;
        }

        if (text.Length == 1) {
            _edit.Insert(text[0]);
        } else {
            _edit.Insert(text);
        }

        ExpandNow();
        RefreshSmileySuggestion();
    }

    public bool AcceptSmileySuggestion() {
        if (!ExpandSmileys) {
            return false;
        }

        RefreshSmileySuggestion();
        if (!HasSmileySuggestion || !_edit.AcceptSmileySuggestion()) {
            return false;
        }

        RefreshSmileySuggestion();
        return true;
    }

    private void ExpandNow() {
        if (ExpandSmileys) {
            _edit.ApplySmileys();
        }
    }

    private void RefreshSmileySuggestion() {
        SmileySuggestionSuffix = "";
        HasSmileySuggestion = false;
        if (!ExpandSmileys || string.IsNullOrEmpty(_edit.Text)) {
            return;
        }

        if (!ChatSmileyShortcuts.TrySuggest(_edit.Text, _edit.Caret, out var hit)) {
            return;
        }

        HasSmileySuggestion = true;
        SmileySuggestionSuffix = hit.Suffix;
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            Hovered = false;
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            if (ReferenceEquals(TypeTarget, this)) {
                TypeTarget = null;
            }

            SmileySuggestionSuffix = "";
            HasSmileySuggestion = false;
            return;
        }

        _gateChars = false;
        Hovered = input.PointerOver(Bounds);
        RememberTypeTarget();
        if ((Hovered && Editing) || _dragging || PointerLocked) {
            UiCursor.RequestText();
        }

        if (Editing && PointerLocked && input.PrimaryPressed(previousInput) && !Hovered) {
            EndEdit();
        }

        if (Hovered && input.PrimaryPressed(previousInput)) {
            BeginEdit(gateChars: true, pointerLocked: true);
        } else if (Focused && !Editing && BeginEditPressed(input, previousInput)) {
            BeginEdit();
        } else if (!Editing && CanTypeToEdit && TryBeginEditFromKeys(input, previousInput, context)) {
            BeginEdit(gateChars: false);
        }

        if (!Editing) {
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            RefreshSmileySuggestion();
            return;
        }

        if (Hovered && input.DoubleClick) {
            _edit.SelectWordAt(CaretFromPoint(context, input.DesignPosition));
            _dragging = false;
        } else if (Hovered && input.PrimaryPressed(previousInput)) {
            var keys = DeviceInput.Keyboard();
            var extend = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
            _edit.SetCaret(CaretFromPoint(context, input.DesignPosition), extend);
            _dragging = true;
        } else if (_dragging && input.PrimaryDown) {
            _edit.SetCaret(CaretFromPoint(context, input.DesignPosition), extend: true);
        } else if (!input.PrimaryDown) {
            _dragging = false;
        }

        var dt = _lastMenuTime < 0 ? 0f : Math.Max(0f, context.MenuTime - _lastMenuTime);
        _lastMenuTime = context.MenuTime;
        var keyboard = DeviceInput.Keyboard();
        var names = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        if (Wrap) {
            HandleWrapArrows(context, keyboard, shift);
        }

        foreach (var action in _poller.Poll(names, ctrl, shift, alt, dt)) {
            if (DeferClipboardChords && action is TextEditAction.Copy or TextEditAction.Cut or TextEditAction.SelectAll) {
                continue;
            }

            if (Wrap && !ctrl && action is TextEditAction.MoveHome or TextEditAction.SelectHome
                or TextEditAction.MoveEnd or TextEditAction.SelectEnd) {
                MoveVisualHomeEnd(context, action is TextEditAction.MoveEnd or TextEditAction.SelectEnd, extend: action is TextEditAction.SelectHome or TextEditAction.SelectEnd);
                continue;
            }

            _edit.Apply(action);
        }

        ExpandNow();
        RefreshSmileySuggestion();
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        UiDraw.Fill(context, Bounds, UiTheme.BgRaised);
        UiDraw.FieldChrome(context, Bounds, Focused || Editing, Hovered);

        var empty = string.IsNullOrEmpty(_edit.Text);
        var shown = empty ? Placeholder : _edit.Text;
        var color = empty ? UiTheme.TextMuted : UiTheme.Text;
        var spans = VisualSpans(context, shown);
        var lineH = UiTypeface.LineBox(Scale, shown);
        var singleLine = !Wrap || spans.Count <= 1;
        float inkTop = 0f, inkBottom = lineH;
        if (singleLine) {
            context.Typeface?.ControlInkVertical(Scale, shown, out inkTop, out inkBottom);
        } else {
            context.Typeface?.InkVertical(Scale, shown, out inkTop, out inkBottom);
        }

        var origin = AlignFieldText(Bounds, 0, lineH, centerX: false);
        if (singleLine) {
            origin.Y = MathF.Round(UiDraw.AlignInk(origin.Y, lineH, inkTop, inkBottom));
        } else {
            origin.Y = Bounds.Y + FieldPadY();
        }

        EnsureCaretVisible(spans);
        var visible = VisibleLineCount(spans.Count);
        var last = Math.Min(spans.Count, _viewLine + visible);
        if (Editing && _edit.HasSelection && !empty) {
            DrawWrappedSelection(context, spans, origin.X, origin.Y, lineH, inkTop, inkBottom);
        }

        for (var i = _viewLine; i < last; i++) {
            var slice = shown.Substring(spans[i].Start, spans[i].Length);
            var y = origin.Y + (i - _viewLine) * lineH;
            UiDraw.Text(context, slice, new Vector2(origin.X, y), color, Scale);
        }

        if (Editing && !empty && SmileySuggestionSuffix.Length > 0) {
            CaretScreen(context, spans, origin.X, origin.Y, lineH, out var ghostX, out var ghostY);
            UiDraw.Text(context, SmileySuggestionSuffix, new Vector2(ghostX, ghostY), UiTheme.TextMuted, Scale);
        }

        if (Editing && (int)(context.MenuTime * 2) % 2 == 0) {
            CaretScreen(context, spans, origin.X, origin.Y, lineH, out var caretX, out var caretY);
            UiDraw.Caret(context, UiDraw.CaretSpan(caretX, 2, caretY, lineH, inkTop, inkBottom));
        }
    }

    public int PreferredHeight(UiContext context) {
        var sample = string.IsNullOrEmpty(_edit.Text) ? " " : _edit.Text;
        var line = UiTypeface.LineBox(Scale, sample);
        var lines = Wrap ? Math.Max(1, VisualSpans(context, _edit.Text).Count) : 1;
        lines = Math.Clamp(lines, Math.Max(1, MinLines), Math.Max(MinLines, MaxLines));
        return Math.Max(UiTheme.TextFieldHeight, FieldPadY() * 2 + (int)MathF.Round(lines * line));
    }

    private int FieldPadY() {
        return Math.Max(PadY, (int)MathF.Round(PadY * Scale / UiType.Caption));
    }

    private int InnerWidth() {
        return Math.Max(8, Bounds.Width - PadX * 2);
    }

    private int VisibleLineCount(int spanCount) {
        var max = Math.Max(MinLines, MaxLines);
        return Math.Clamp(Math.Max(1, spanCount), Math.Max(1, MinLines), max);
    }

    private List<(int Start, int Length)> VisualSpans(UiContext context, string text) {
        text ??= "";
        if (!Wrap || InnerWidth() <= 0) {
            return [(0, text.Length)];
        }

        var width = InnerWidth();
        if (text == _wrapText && width == _wrapWidth && Scale == _wrapScale && _wrapSpans.Count > 0) {
            return _wrapSpans;
        }

        _wrapText = text;
        _wrapWidth = width;
        _wrapScale = Scale;
        _wrapSpans = UiTextFit.WrapSpans(text, width, sample => UiDraw.Measure(context, sample, Scale).X);
        return _wrapSpans;
    }

    private int CaretFromPoint(UiContext context, Point pointer) {
        var spans = VisualSpans(context, _edit.Text);
        if (spans.Count == 0 || _edit.Text.Length == 0) {
            return 0;
        }

        var lineH = Math.Max(1f, UiTypeface.LineBox(Scale, _edit.Text));
        var originY = Wrap ? Bounds.Y + FieldPadY() : Bounds.Y;
        var row = Wrap
            ? _viewLine + (int)MathF.Floor((pointer.Y - originY) / lineH)
            : 0;
        row = Math.Clamp(row, 0, spans.Count - 1);
        var span = spans[row];
        var slice = _edit.Text.Substring(span.Start, span.Length);
        return span.Start + CaretFromX(context, slice, pointer.X);
    }

    private int CaretFromX(UiContext context, string line, int x) {
        var local = x - (Bounds.X + PadX);
        if (local <= 0 || line.Length == 0) {
            return 0;
        }

        var best = 0;
        var i = 0;
        while (i < line.Length) {
            var next = UiTextFit.Advance(line, i);
            var width = UiDraw.Measure(context, line[..next], Scale).X;
            if (width <= local) {
                best = next;
                i = next;
                continue;
            }

            var prev = i == 0 ? 0f : UiDraw.Measure(context, line[..i], Scale).X;
            return local - prev < width - local ? i : next;
        }

        return best;
    }

    private static int RowOf(int index, List<(int Start, int Length)> spans) {
        for (var i = 0; i < spans.Count; i++) {
            var end = spans[i].Start + spans[i].Length;
            if (index < end || i == spans.Count - 1) {
                if (index >= spans[i].Start) {
                    return i;
                }
            }
        }

        return Math.Max(0, spans.Count - 1);
    }

    private void EnsureCaretVisible(List<(int Start, int Length)> spans) {
        if (!Wrap || spans.Count == 0) {
            _viewLine = 0;
            return;
        }

        var row = RowOf(_edit.Caret, spans);
        var visible = VisibleLineCount(spans.Count);
        if (row < _viewLine) {
            _viewLine = row;
        } else if (row >= _viewLine + visible) {
            _viewLine = row - visible + 1;
        }

        _viewLine = Math.Clamp(_viewLine, 0, Math.Max(0, spans.Count - visible));
    }

    private void HandleWrapArrows(UiContext context, KeyboardState keyboard, bool shift) {
        var up = keyboard.IsKeyDown(Keys.Up);
        var down = keyboard.IsKeyDown(Keys.Down);
        if (up && !_prevUp) {
            MoveVisual(context, -1, shift);
        }

        if (down && !_prevDown) {
            MoveVisual(context, 1, shift);
        }

        _prevUp = up;
        _prevDown = down;
    }

    private void MoveVisual(UiContext context, int delta, bool extend) {
        var spans = VisualSpans(context, _edit.Text);
        if (spans.Count == 0) {
            return;
        }

        var row = Math.Clamp(RowOf(_edit.Caret, spans) + delta, 0, spans.Count - 1);
        var current = spans[RowOf(_edit.Caret, spans)];
        var x = Bounds.X + PadX + UiDraw.Measure(context, _edit.Text.Substring(current.Start, Math.Max(0, _edit.Caret - current.Start)), Scale).X;
        var target = spans[row];
        var slice = _edit.Text.Substring(target.Start, target.Length);
        _edit.SetCaret(target.Start + CaretFromX(context, slice, (int)MathF.Round(x)), extend);
    }

    private void MoveVisualHomeEnd(UiContext context, bool end, bool extend) {
        var spans = VisualSpans(context, _edit.Text);
        if (spans.Count == 0) {
            return;
        }

        var span = spans[RowOf(_edit.Caret, spans)];
        _edit.SetCaret(end ? span.Start + span.Length : span.Start, extend);
    }

    private void CaretScreen(
        UiContext context,
        List<(int Start, int Length)> spans,
        float originX,
        float originY,
        float lineH,
        out int caretX,
        out float caretY) {
        var text = _edit.Text;
        var row = RowOf(_edit.Caret, spans);
        var span = spans[Math.Clamp(row, 0, Math.Max(0, spans.Count - 1))];
        var prefix = text.Length == 0 ? "" : text.Substring(span.Start, Math.Clamp(_edit.Caret - span.Start, 0, span.Length));
        caretX = (int)MathF.Round(originX + UiDraw.Measure(context, prefix, Scale).X);
        caretY = originY + (row - _viewLine) * lineH;
    }

    private void DrawWrappedSelection(
        UiContext context,
        List<(int Start, int Length)> spans,
        float originX,
        float originY,
        float lineH,
        float inkTop,
        float inkBottom) {
        var text = _edit.Text;
        var from = Utf8Text.AlignDown(text, _edit.SelectionStart);
        var to = Utf8Text.AlignEnd(text, _edit.SelectionStart + _edit.SelectionLength);
        var visible = VisibleLineCount(spans.Count);
        var last = Math.Min(spans.Count, _viewLine + visible);
        for (var i = _viewLine; i < last; i++) {
            var a = Math.Max(from, spans[i].Start);
            var b = Math.Min(to, spans[i].Start + spans[i].Length);
            if (b <= a) {
                continue;
            }

            var x0 = originX + UiDraw.Measure(context, text.Substring(spans[i].Start, a - spans[i].Start), Scale).X;
            var x1 = originX + UiDraw.Measure(context, text.Substring(spans[i].Start, b - spans[i].Start), Scale).X;
            var y = originY + (i - _viewLine) * lineH;
            UiDraw.TextSelection(context, UiDraw.TextSelectSpan(x0, x1, y, lineH, inkTop, inkBottom));
        }
    }

    public static Vector2 AlignFieldText(Rectangle bounds, float textWidth, float glyphHeight, bool centerX) {
        var inner = new Rectangle(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
        var x = centerX
            ? inner.X + (inner.Width - textWidth) * 0.5f
            : inner.X + PadX - 1;
        var y = inner.Y + (inner.Height - glyphHeight) * 0.5f;
        return new Vector2(MathF.Round(x), MathF.Round(y));
    }

    public static bool BeginEditPressed(UiInputSnapshot input, UiInputSnapshot previous) {
        return input.ConfirmPressed(previous) || input.EditCellPressed(previous);
    }

    private void RememberTypeTarget() {
        if (Editing || Focused) {
            TypeTarget = this;
            return;
        }

        if (ReferenceEquals(TypeTarget, this)) {
            TypeTarget = null;
        }
    }

    private static bool TryBeginEditFromKeys(UiInputSnapshot input, UiInputSnapshot previous, UiContext context) {
        _ = input;
        _ = previous;
        _ = context;
        var keyboard = DeviceInput.Keyboard();
        var names = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var action = TextEditMap.Match(names, ctrl, shift, alt);
        return action is not null && TextEditMap.Mutates(action.Value);
    }
}
