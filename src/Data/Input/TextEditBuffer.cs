namespace T1InvRec.Data.Input;

/// <summary>
///     Single-line caret, selection, and word-aware edits. Headless so menus, chat, and the terminal share it.
/// </summary>
public sealed class TextEditBuffer {
    private const int MaxHistory = 128;

    private string _text = "";
    private int _caret;
    private int _anchor;
    private readonly List<(string Text, int Caret, int Anchor)> _undo = [];
    private readonly List<(string Text, int Caret, int Anchor)> _redo = [];
    private bool _coalesceTyping;
    private bool _restoring;

    public int MaxLength { get; set; } = 512;

    public string Text => _text;

    public int Caret => _caret;

    public int Anchor => _anchor;

    public bool HasSelection => _caret != _anchor;

    public int SelectionStart => Math.Min(_caret, _anchor);

    public int SelectionLength => Math.Abs(_caret - _anchor);

    public string SelectedText => HasSelection ? _text.Substring(SelectionStart, SelectionLength) : "";

    public void Clear() {
        SetText("");
    }

    public void SetText(string text, int? caret = null) {
        _text = text ?? "";
        if (_text.Length > MaxLength) {
            _text = _text[..MaxLength];
        }

        var pos = caret ?? _text.Length;
        _caret = Math.Clamp(pos, 0, _text.Length);
        _anchor = _caret;
        if (!_restoring) {
            _undo.Clear();
            _redo.Clear();
            _coalesceTyping = false;
        }
    }

    public void Insert(char ch) {
        if (char.IsControl(ch)) {
            return;
        }

        Insert(ch.ToString(), coalesceTyping: true);
    }

    public void Insert(string text) {
        Insert(text, coalesceTyping: false);
    }

    private void Insert(string text, bool coalesceTyping) {
        text ??= "";
        if (text.Length > MaxLength + 8) {
            text = LimitUtf16(text, MaxLength + 8);
        }

        text = FilterTypable(text);
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var recoverable = HasSelection ? SelectionLength : 0;
        var remaining = MaxLength - _text.Length + recoverable;
        if (remaining <= 0) {
            return;
        }

        Capture(coalesceTyping);
        DeleteSelection();
        remaining = MaxLength - _text.Length;
        if (remaining <= 0) {
            return;
        }

        if (text.Length > remaining) {
            text = LimitUtf16(text, remaining);
            if (text.Length == 0) {
                return;
            }
        }

        _text = _text.Insert(_caret, text);
        _caret += text.Length;
        _anchor = _caret;
    }

    /// <summary>Keeps newlines and every non-control code unit, including surrogates and symbols.</summary>
    public static string FilterTypable(string text) {
        if (string.IsNullOrEmpty(text)) {
            return "";
        }

        var builder = new System.Text.StringBuilder(text.Length);
        foreach (var character in text) {
            if (character == '\r') {
                continue;
            }

            if (character == '\t') {
                builder.Append(' ');
                continue;
            }

            if (character == '\n' || !char.IsControl(character)) {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    public static string LimitUtf16(string text, int maxLength) {
        if (string.IsNullOrEmpty(text) || maxLength <= 0) {
            return "";
        }

        if (text.Length <= maxLength) {
            return text;
        }

        var n = maxLength;
        if (char.IsHighSurrogate(text[n - 1])) {
            n--;
        }

        return n <= 0 ? "" : text[..n];
    }

    public void ReplaceRange(int start, int length, string replacement) {
        start = Math.Clamp(start, 0, _text.Length);
        length = Math.Clamp(length, 0, _text.Length - start);
        replacement ??= "";
        if (length == 0 && replacement.Length == 0) {
            return;
        }

        Capture(coalesceTyping: false);
        _text = _text.Remove(start, length).Insert(start, replacement);
        if (_text.Length > MaxLength) {
            _text = LimitUtf16(_text, MaxLength);
        }

        _caret = Math.Clamp(start + replacement.Length, 0, _text.Length);
        _anchor = _caret;
    }

    public void SetCaret(int index, bool extend = false) {
        _caret = Math.Clamp(index, 0, _text.Length);
        if (!extend) {
            _anchor = _caret;
        }

        _coalesceTyping = false;
    }

    public void SelectWordAt(int index) {
        if (_text.Length == 0) {
            _caret = 0;
            _anchor = 0;
            return;
        }

        index = Math.Clamp(index, 0, _text.Length);
        if (index == _text.Length) {
            index--;
        }

        var start = WordLeft(_text, index + 1);
        var end = WordRight(_text, start);
        _anchor = start;
        _caret = end;
        _coalesceTyping = false;
    }

    public void Apply(TextEditAction action) {
        switch (action) {
            case TextEditAction.MoveLeft:
                Move(-1, extend: false);
                break;
            case TextEditAction.MoveRight:
                Move(1, extend: false);
                break;
            case TextEditAction.MoveWordLeft:
                SetCaret(WordLeft(_text, _caret));
                break;
            case TextEditAction.MoveWordRight:
                SetCaret(WordRight(_text, _caret));
                break;
            case TextEditAction.MoveHome:
                SetCaret(0);
                break;
            case TextEditAction.MoveEnd:
                SetCaret(_text.Length);
                break;
            case TextEditAction.SelectLeft:
                Move(-1, extend: true);
                break;
            case TextEditAction.SelectRight:
                Move(1, extend: true);
                break;
            case TextEditAction.SelectWordLeft:
                SetCaret(WordLeft(_text, _caret), extend: true);
                break;
            case TextEditAction.SelectWordRight:
                SetCaret(WordRight(_text, _caret), extend: true);
                break;
            case TextEditAction.SelectHome:
                SetCaret(0, extend: true);
                break;
            case TextEditAction.SelectEnd:
                SetCaret(_text.Length, extend: true);
                break;
            case TextEditAction.SelectAll:
                _coalesceTyping = false;
                _anchor = 0;
                _caret = _text.Length;
                break;
            case TextEditAction.Backspace:
                Backspace();
                break;
            case TextEditAction.Delete:
                Delete();
                break;
            case TextEditAction.DeleteWordBack:
                DeleteWordBack();
                break;
            case TextEditAction.DeleteWordForward:
                DeleteWordForward();
                break;
            case TextEditAction.Copy:
                Copy();
                break;
            case TextEditAction.Cut:
                Cut();
                break;
            case TextEditAction.Paste:
                Insert(TextClipboard.Get(), coalesceTyping: false);
                break;
            case TextEditAction.Undo:
                Undo();
                break;
            case TextEditAction.Redo:
                Redo();
                break;
        }
    }

    public void Backspace() {
        if (HasSelection) {
            Capture(false);
            DeleteSelection();
            return;
        }

        if (_caret <= 0) {
            return;
        }

        Capture(false);
        var from = Step(_caret, -1);
        _text = _text.Remove(from, _caret - from);
        _caret = from;
        _anchor = _caret;
    }

    public void Delete() {
        if (HasSelection) {
            Capture(false);
            DeleteSelection();
            return;
        }

        if (_caret >= _text.Length) {
            return;
        }

        Capture(false);
        var to = Step(_caret, 1);
        _text = _text.Remove(_caret, to - _caret);
        _anchor = _caret;
    }

    private void DeleteWordBack() {
        if (HasSelection) {
            Capture(false);
            DeleteSelection();
            return;
        }

        var from = WordLeft(_text, _caret);
        if (from == _caret) {
            return;
        }

        Capture(false);
        _text = _text.Remove(from, _caret - from);
        _caret = from;
        _anchor = _caret;
    }

    private void DeleteWordForward() {
        if (HasSelection) {
            Capture(false);
            DeleteSelection();
            return;
        }

        var to = WordRight(_text, _caret);
        if (to == _caret) {
            return;
        }

        Capture(false);
        _text = _text.Remove(_caret, to - _caret);
        _anchor = _caret;
    }

    private void Copy() {
        if (!HasSelection) {
            return;
        }

        TextClipboard.Set(SelectedText);
    }

    private void Cut() {
        if (!HasSelection) {
            return;
        }

        TextClipboard.Set(SelectedText);
        Capture(false);
        DeleteSelection();
    }

    private void Capture(bool coalesceTyping) {
        if (_restoring) {
            return;
        }

        if (coalesceTyping && _coalesceTyping) {
            return;
        }

        _undo.Add((_text, _caret, _anchor));
        if (_undo.Count > MaxHistory) {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        _coalesceTyping = coalesceTyping;
    }

    private void Undo() {
        if (_undo.Count == 0) {
            return;
        }

        _redo.Add((_text, _caret, _anchor));
        Restore(_undo[^1]);
        _undo.RemoveAt(_undo.Count - 1);
    }

    private void Redo() {
        if (_redo.Count == 0) {
            return;
        }

        _undo.Add((_text, _caret, _anchor));
        Restore(_redo[^1]);
        _redo.RemoveAt(_redo.Count - 1);
    }

    private void Restore((string Text, int Caret, int Anchor) snap) {
        _restoring = true;
        _text = snap.Text;
        _caret = Math.Clamp(snap.Caret, 0, _text.Length);
        _anchor = Math.Clamp(snap.Anchor, 0, _text.Length);
        _restoring = false;
        _coalesceTyping = false;
    }

    private void DeleteSelection() {
        if (!HasSelection) {
            return;
        }

        var start = SelectionStart;
        _text = _text.Remove(start, SelectionLength);
        _caret = start;
        _anchor = start;
    }

    private void Move(int delta, bool extend) {
        if (!extend && HasSelection) {
            _caret = delta < 0 ? SelectionStart : SelectionStart + SelectionLength;
            _anchor = _caret;
            return;
        }

        SetCaret(Step(_caret, delta), extend);
    }

    private int Step(int from, int delta) {
        if (delta < 0) {
            if (from <= 0) {
                return 0;
            }

            return from >= 2 && char.IsLowSurrogate(_text[from - 1]) && char.IsHighSurrogate(_text[from - 2])
                ? from - 2
                : from - 1;
        }

        if (from >= _text.Length) {
            return _text.Length;
        }

        return from + 1 < _text.Length && char.IsHighSurrogate(_text[from]) && char.IsLowSurrogate(_text[from + 1])
            ? from + 2
            : from + 1;
    }

    internal static bool IsWordChar(char c) {
        return char.IsLetterOrDigit(c) || c == '_';
    }

    internal static int WordLeft(string text, int index) {
        if (index <= 0) {
            return 0;
        }

        var i = Math.Min(index, text.Length) - 1;
        while (i > 0 && char.IsWhiteSpace(text[i])) {
            i--;
        }

        if (IsWordChar(text[i])) {
            while (i > 0 && IsWordChar(text[i - 1])) {
                i--;
            }
        } else {
            while (i > 0 && !IsWordChar(text[i - 1]) && !char.IsWhiteSpace(text[i - 1])) {
                i--;
            }
        }

        return i;
    }

    internal static int WordRight(string text, int index) {
        var i = Math.Clamp(index, 0, text.Length);
        if (i >= text.Length) {
            return text.Length;
        }

        if (IsWordChar(text[i])) {
            while (i < text.Length && IsWordChar(text[i])) {
                i++;
            }
        } else if (!char.IsWhiteSpace(text[i])) {
            while (i < text.Length && !IsWordChar(text[i]) && !char.IsWhiteSpace(text[i])) {
                i++;
            }
        }

        while (i < text.Length && char.IsWhiteSpace(text[i])) {
            i++;
        }

        return i;
    }
}
