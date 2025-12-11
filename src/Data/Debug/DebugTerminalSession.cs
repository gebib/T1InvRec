namespace T1InvRec.Data.Debug;

/// <summary>
///     Headless debug REPL: input line, caret, history, scrollback. Drawing is the client's job.
/// </summary>
public sealed class DebugTerminalSession {
    public const int MaxScrollback = 512;
    public const int MaxInputLength = 512;

    private readonly List<DebugLogLine> _scrollback = [];
    private readonly List<string> _history = [];
    private int _historyIndex = -1;

    public DebugTerminalSession(DebugCommandRegistry registry, DebugRuntimeState runtime) {
        Registry = registry;
        Runtime = runtime;
    }

    public DebugCommandRegistry Registry { get; }
    public DebugRuntimeState Runtime { get; }

    public string InputLine { get; private set; } = "";
    public int Caret { get; private set; }
    public IReadOnlyList<DebugLogLine> Scrollback => _scrollback;

    public void WriteBanner() {
        if (_scrollback.Count > 0) {
            return;
        }

        WriteLine("Debug terminal");
        WriteLine("Type help for commands. Esc closes. quit closes this overlay, not the app.");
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
        if (char.IsControl(ch) || InputLine.Length >= MaxInputLength) {
            return;
        }

        InputLine = InputLine.Insert(Caret, ch.ToString());
        Caret++;
        _historyIndex = -1;
    }

    public void InsertText(string text) {
        foreach (var ch in text) {
            Insert(ch);
        }
    }

    public void Backspace() {
        if (Caret <= 0) {
            return;
        }

        InputLine = InputLine.Remove(Caret - 1, 1);
        Caret--;
        _historyIndex = -1;
    }

    public void Delete() {
        if (Caret >= InputLine.Length) {
            return;
        }

        InputLine = InputLine.Remove(Caret, 1);
        _historyIndex = -1;
    }

    public void MoveCaret(int delta) {
        Caret = Math.Clamp(Caret + delta, 0, InputLine.Length);
    }

    public void MoveCaretToStart() {
        Caret = 0;
    }

    public void MoveCaretToEnd() {
        Caret = InputLine.Length;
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
            InputLine = "";
            Caret = 0;
            return;
        }

        ApplyHistory();
    }

    public void Submit() {
        var line = InputLine.Trim();
        InputLine = "";
        Caret = 0;
        _historyIndex = -1;
        if (line.Length == 0) {
            return;
        }

        _history.Add(line);
        WriteLine("> " + line, DebugLogKind.Input);
        Registry.Execute(line, this);
    }

    private void ApplyHistory() {
        InputLine = _history[_historyIndex];
        Caret = InputLine.Length;
    }
}
