using T1InvRec.Data.Input;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Headless debug REPL: input line, caret, history, scrollback. Drawing is the client's job.
/// </summary>
public sealed class DebugTerminalSession {
    public const int MaxScrollback = 512;
    public const int MaxInputLength = 512;

    private readonly TextEditBuffer _edit = new() { MaxLength = MaxInputLength };
    private readonly List<DebugLogLine> _scrollback = [];
    private readonly List<string> _history = [];
    private int _historyIndex = -1;

    public DebugTerminalSession(DebugCommandRegistry registry, DebugRuntimeState runtime) {
        Registry = registry;
        Runtime = runtime;
    }

    public DebugCommandRegistry Registry { get; }
    public DebugRuntimeState Runtime { get; }

    public string InputLine => _edit.Text;
    public int Caret => _edit.Caret;
    public int Anchor => _edit.Anchor;
    public bool HasSelection => _edit.HasSelection;
    public int SelectionStart => _edit.SelectionStart;
    public int SelectionLength => _edit.SelectionLength;
    public IReadOnlyList<DebugLogLine> Scrollback => _scrollback;

    /// <summary>Un-typed tail of the best matching command, empty if none or caret is not at the command token.</summary>
    public string SuggestionSuffix {
        get {
            if (!TryCommandToken(out var start, out var length) || Caret != start + length) {
                return "";
            }

            var token = InputLine.Substring(start, length);
            var match = Registry.Suggest(token);
            if (match is null || match.Length <= token.Length) {
                return "";
            }

            return match[token.Length..];
        }
    }

    public void WriteBanner() {
        if (_scrollback.Count > 0) {
            return;
        }

        WriteLine("Debug terminal", DebugLogKind.Banner);
        WriteLine("Type help for commands. Tab completes. Esc closes. quit closes this overlay, not the app.", DebugLogKind.Banner);
    }

    public void WriteLine(string line, DebugLogKind kind = DebugLogKind.Output) {
        foreach (var part in line.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n')) {
            _scrollback.Add(new DebugLogLine(part, kind));
        }

        while (_scrollback.Count > MaxScrollback) {
            _scrollback.RemoveAt(0);
        }
    }

    public void WriteError(string line) {
        WriteLine(line, DebugLogKind.Error);
    }

    public void Clear() {
        _scrollback.Clear();
    }

    public void Insert(char ch) {
        _edit.Insert(ch);
        _historyIndex = -1;
    }

    public void InsertText(string text) {
        _edit.Insert(text);
        _historyIndex = -1;
    }

    public void ApplyEdit(TextEditAction action) {
        _edit.Apply(action);
        _historyIndex = -1;
    }

    public void SetCaret(int index, bool extend = false) {
        _edit.SetCaret(index, extend);
    }

    public void SelectWordAt(int index) {
        _edit.SelectWordAt(index);
    }

    /// <summary>
    ///     Tab-completes the command token. First Tab fills the best match; later Tabs cycle.
    ///     Right-arrow at the end of the token accepts the ghost suffix.
    /// </summary>
    public bool TabComplete(int direction = 1) {
        if (!TryCommandToken(out var start, out var length)) {
            return false;
        }

        var token = InputLine.Substring(start, length);
        var matches = Registry.CompletionsFor(token);
        if (matches.Count == 0) {
            return false;
        }

        var current = -1;
        for (var i = 0; i < matches.Count; i++) {
            if (string.Equals(matches[i], token, StringComparison.OrdinalIgnoreCase)) {
                current = i;
                break;
            }
        }

        var next = current < 0
            ? (direction < 0 ? matches.Count - 1 : 0)
            : (current + direction + matches.Count * 4) % matches.Count;
        ReplaceRange(start, length, matches[next]);
        return true;
    }

    public bool AcceptSuggestion() {
        var suffix = SuggestionSuffix;
        if (suffix.Length == 0) {
            return false;
        }

        InsertText(suffix);
        return true;
    }

    public void Backspace() {
        _edit.Apply(TextEditAction.Backspace);
        _historyIndex = -1;
    }

    public void Delete() {
        _edit.Apply(TextEditAction.Delete);
        _historyIndex = -1;
    }

    public void MoveCaret(int delta) {
        if (delta < 0) {
            _edit.Apply(TextEditAction.MoveLeft);
        } else if (delta > 0) {
            _edit.Apply(TextEditAction.MoveRight);
        }
    }

    public void MoveCaretToStart() {
        _edit.Apply(TextEditAction.MoveHome);
    }

    public void MoveCaretToEnd() {
        _edit.Apply(TextEditAction.MoveEnd);
    }

    public void HistoryPrevious() {
        if (_history.Count == 0) {
            return;
        }

        if (_historyIndex < 0) {
            _historyIndex = _history.Count - 1;
        } else if (_historyIndex > 0) {
            _historyIndex--;
        }

        ApplyHistory();
    }

    public void HistoryNext() {
        if (_historyIndex < 0) {
            return;
        }

        _historyIndex++;
        if (_historyIndex >= _history.Count) {
            _historyIndex = -1;
            _edit.Clear();
            return;
        }

        ApplyHistory();
    }

    public void Submit() {
        var line = InputLine.Trim();
        _edit.Clear();
        _historyIndex = -1;
        if (line.Length == 0) {
            return;
        }

        _history.Add(line);
        WriteLine("> " + line, DebugLogKind.Input);
        Registry.Execute(line, this);
    }

    private void ApplyHistory() {
        _edit.SetText(_history[_historyIndex]);
    }

    private bool TryCommandToken(out int start, out int length) {
        start = 0;
        length = 0;
        var line = InputLine;
        while (start < line.Length && char.IsWhiteSpace(line[start])) {
            start++;
        }

        if (start >= line.Length) {
            return false;
        }

        var end = start;
        while (end < line.Length && !char.IsWhiteSpace(line[end])) {
            end++;
        }

        if (Caret < start || Caret > end) {
            return false;
        }

        length = end - start;
        return length > 0;
    }

    private void ReplaceRange(int start, int length, string replacement) {
        _edit.ReplaceRange(start, length, replacement);
        _historyIndex = -1;
    }
}
