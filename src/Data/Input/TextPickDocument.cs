namespace T1InvRec.Data.Input;

public readonly record struct TextPickPos(int Line, int Col);

/// <summary>
///     Read-only caret/selection over a list of lines (terminal log, chat history). Copy-only.
/// </summary>
public sealed class TextPickDocument {
    private string[] _lines = [];

    public IReadOnlyList<string> Lines => _lines;

    public TextPickPos Anchor { get; private set; }

    public TextPickPos Caret { get; private set; }

    public bool Armed { get; set; }

    public bool HasSelection => Anchor.Line != Caret.Line || Anchor.Col != Caret.Col;

    public void SetLines(IReadOnlyList<string> lines) {
        _lines = lines.Count == 0 ? [] : lines.Select(line => line ?? "").ToArray();
        Anchor = Clamp(Anchor);
        Caret = Clamp(Caret);
    }

    public void ClearSelection() {
        Anchor = Caret;
        Armed = false;
    }

    public void SetCaret(int line, int col, bool extend = false) {
        Caret = Clamp(new TextPickPos(line, col));
        if (!extend) {
            Anchor = Caret;
        }

        Armed = true;
    }

    public void SelectWord(int line, int col) {
        if (_lines.Length == 0) {
            return;
        }

        line = Math.Clamp(line, 0, _lines.Length - 1);
        var text = _lines[line];
        col = Math.Clamp(col, 0, text.Length);
        var start = TextEditBuffer.WordLeft(text, Math.Min(text.Length, col + (col < text.Length ? 1 : 0)));
        var end = TextEditBuffer.WordRight(text, start);
        Anchor = new TextPickPos(line, start);
        Caret = new TextPickPos(line, end);
        Armed = true;
    }

    public void SelectLine(int line) {
        if (_lines.Length == 0) {
            return;
        }

        line = Math.Clamp(line, 0, _lines.Length - 1);
        Anchor = new TextPickPos(line, 0);
        Caret = new TextPickPos(line, _lines[line].Length);
        Armed = true;
    }

    public void SelectAll() {
        if (_lines.Length == 0) {
            return;
        }

        Anchor = new TextPickPos(0, 0);
        Caret = new TextPickPos(_lines.Length - 1, _lines[^1].Length);
        Armed = true;
    }

    public string SelectedText() {
        if (_lines.Length == 0 || !HasSelection) {
            return "";
        }

        var (from, to) = Ordered();
        if (from.Line == to.Line) {
            var line = _lines[from.Line];
            var start = Math.Clamp(from.Col, 0, line.Length);
            var end = Math.Clamp(to.Col, 0, line.Length);
            return start < end ? line[start..end] : "";
        }

        var parts = new List<string>();
        var first = _lines[from.Line];
        parts.Add(first[Math.Clamp(from.Col, 0, first.Length)..]);
        for (var i = from.Line + 1; i < to.Line; i++) {
            parts.Add(_lines[i]);
        }

        var last = _lines[to.Line];
        parts.Add(last[..Math.Clamp(to.Col, 0, last.Length)]);
        return string.Join('\n', parts);
    }

    public string Line(int index) {
        if (index < 0 || index >= _lines.Length) {
            return "";
        }

        return _lines[index];
    }

    public void CopySelectionOrLine(int hoverLine) {
        var text = SelectedText();
        if (text.Length == 0 && hoverLine >= 0 && hoverLine < _lines.Length) {
            text = _lines[hoverLine];
        }

        if (text.Length > 0) {
            TextClipboard.Set(text);
        }
    }

    public bool TryApply(TextEditAction action, int hoverLine = -1) {
        switch (action) {
            case TextEditAction.Copy:
                CopySelectionOrLine(hoverLine);
                return HasSelection || (hoverLine >= 0 && hoverLine < _lines.Length);
            case TextEditAction.SelectAll:
                SelectAll();
                return _lines.Length > 0;
            case TextEditAction.MoveLeft:
                Move(-1, 0, extend: false);
                return true;
            case TextEditAction.MoveRight:
                Move(1, 0, extend: false);
                return true;
            case TextEditAction.SelectLeft:
                Move(-1, 0, extend: true);
                return true;
            case TextEditAction.SelectRight:
                Move(1, 0, extend: true);
                return true;
            case TextEditAction.MoveWordLeft:
                MoveWord(-1, extend: false);
                return true;
            case TextEditAction.MoveWordRight:
                MoveWord(1, extend: false);
                return true;
            case TextEditAction.SelectWordLeft:
                MoveWord(-1, extend: true);
                return true;
            case TextEditAction.SelectWordRight:
                MoveWord(1, extend: true);
                return true;
            case TextEditAction.MoveHome:
                SetCaret(Caret.Line, 0);
                return true;
            case TextEditAction.MoveEnd:
                SetCaret(Caret.Line, Line(Caret.Line).Length);
                return true;
            case TextEditAction.SelectHome:
                SetCaret(Caret.Line, 0, extend: true);
                return true;
            case TextEditAction.SelectEnd:
                SetCaret(Caret.Line, Line(Caret.Line).Length, extend: true);
                return true;
            default:
                return false;
        }
    }

    public (TextPickPos From, TextPickPos To) Ordered() {
        var a = Anchor;
        var b = Caret;
        if (a.Line < b.Line || (a.Line == b.Line && a.Col <= b.Col)) {
            return (a, b);
        }

        return (b, a);
    }

    private void Move(int colDelta, int lineDelta, bool extend) {
        if (_lines.Length == 0) {
            return;
        }

        var line = Caret.Line + lineDelta;
        var col = Caret.Col + colDelta;
        if (colDelta < 0 && Caret.Col == 0 && Caret.Line > 0) {
            line = Caret.Line - 1;
            col = _lines[line].Length;
        } else if (colDelta > 0 && Caret.Col >= Line(Caret.Line).Length && Caret.Line < _lines.Length - 1) {
            line = Caret.Line + 1;
            col = 0;
        }

        SetCaret(line, col, extend);
    }

    private void MoveWord(int direction, bool extend) {
        if (_lines.Length == 0) {
            return;
        }

        var line = Caret.Line;
        var text = _lines[line];
        var col = direction < 0
            ? TextEditBuffer.WordLeft(text, Caret.Col)
            : TextEditBuffer.WordRight(text, Caret.Col);
        if (direction < 0 && col == Caret.Col && line > 0) {
            line--;
            col = TextEditBuffer.WordLeft(_lines[line], _lines[line].Length);
        } else if (direction > 0 && col == Caret.Col && line < _lines.Length - 1) {
            line++;
            col = TextEditBuffer.WordRight(_lines[line], 0);
        }

        SetCaret(line, col, extend);
    }

    private TextPickPos Clamp(TextPickPos pos) {
        if (_lines.Length == 0) {
            return new TextPickPos(0, 0);
        }

        var line = Math.Clamp(pos.Line, 0, _lines.Length - 1);
        var col = Math.Clamp(pos.Col, 0, _lines[line].Length);
        return new TextPickPos(line, col);
    }
}
