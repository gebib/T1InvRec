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
    private readonly DebugCommandHistory _history;
    private int _historyIndex = -1;
    private string? _tabStem;
    private int _tabSlot = -1;

    public DebugTerminalSession(
        DebugCommandRegistry registry,
        DebugRuntimeState runtime,
        DebugCommandHistory? history = null) {
        Registry = registry;
        Runtime = runtime;
        _history = history ?? new DebugCommandHistory(registry: registry);
    }

    public DebugCommandRegistry Registry { get; }
    public DebugRuntimeState Runtime { get; }
    public DebugCommandHistory History => _history;
    public Action? PersistHistory { get; set; }
    public DebugTerminalProgress Progress { get; } = new();
    /// <summary>When true, long work is pumped by the client frame loop so a progress bar can animate.</summary>
    public bool PumpWorkExternally { get; set; }

    private IDebugTerminalWork? _work;

    public string InputLine => _edit.Text;
    public int Caret => _edit.Caret;
    public int Anchor => _edit.Anchor;
    public bool HasSelection => _edit.HasSelection;
    public int SelectionStart => _edit.SelectionStart;
    public int SelectionLength => _edit.SelectionLength;
    public IReadOnlyList<DebugLogLine> Scrollback => _scrollback;

    /// <summary>Un-typed tail of a prefix match, empty if none, not a prefix, or caret is not at the token end.</summary>
    public string SuggestionSuffix {
        get {
            if (!TrySuggested(out var token, out var match, out _, out _)
                || !IsPrefix(token, match)
                || match.Length <= token.Length) {
                return "";
            }

            return match[token.Length..];
        }
    }

    /// <summary>Full command to replace the token when the ghost is not a simple prefix suffix.</summary>
    public string SuggestionHint {
        get {
            if (!TrySuggested(out var token, out var match, out _, out _)) {
                return "";
            }

            return IsPrefix(token, match) ? "" : match;
        }
    }

    public IReadOnlyList<(string Text, bool Required, bool Placeholder)> InputPaint =>
        DebugCommandParams.Paint(InputLine, CommandParams());

    public IReadOnlyList<DebugCommandParam> RemainingPlaceholders {
        get {
            if (HasSelection || Caret != InputLine.Length) {
                return [];
            }

            var parms = CommandParams();
            if (parms.Count == 0) {
                parms = PrefixSuggestedParams();
            }

            if (!DebugCommandParams.HasTemplate(parms)) {
                return [];
            }

            var filled = Math.Max(0, DebugLineParser.Tokenize(InputLine).Count - 1);
            if (filled >= parms.Count) {
                return [];
            }

            return parms.Skip(filled).ToArray();
        }
    }

    public void WriteBanner() {
        // Title and control keys are overlay chrome, not scrollback.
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
        ForgetTab();
    }

    public void InsertText(string text) {
        _edit.Insert(text);
        _historyIndex = -1;
        ForgetTab();
    }

    public void ApplyEdit(TextEditAction action) {
        _edit.Apply(action);
        _historyIndex = -1;
        ForgetTab();
    }

    public void SetCaret(int index, bool extend = false) {
        _edit.SetCaret(index, extend);
        ForgetTab();
    }

    public void SelectWordAt(int index) {
        _edit.SelectWordAt(index);
        ForgetTab();
    }

    /// <summary>
    ///     Tab-completes the token under the caret (command or argument). First Tab fills
    ///     the best match; later Tabs cycle. Right-arrow at the end accepts the ghost suffix.
    /// </summary>
    public bool TabComplete(int direction = 1) {
        if (TryFillPlaceholders()) {
            return true;
        }

        if (!TryTabTarget(out var start, out var length, out var index, out var query)) {
            return false;
        }

        var token = length == 0 ? "" : InputLine.Substring(start, length);
        if (IsPlaceholderToken(index, token)) {
            query = "";
            _tabStem = "";
            _tabSlot = index;
        }

        if (_tabStem is null || _tabSlot != index) {
            _tabStem = query;
            _tabSlot = index;
        }

        var matches = CompletionsAt(index, _tabStem);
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
        FinishToken(start, length, matches[next]);
        return true;
    }

    public bool AcceptSuggestion() {
        if (TrySuggested(out var token, out var match, out var start, out var length)
            && !string.Equals(token, match, StringComparison.Ordinal)) {
            FinishToken(start, length, match);
            return true;
        }

        return TryAcceptPlaceholderGhost();
    }

    public void Backspace() {
        _edit.Apply(TextEditAction.Backspace);
        _historyIndex = -1;
        ForgetTab();
    }

    public void Delete() {
        _edit.Apply(TextEditAction.Delete);
        _historyIndex = -1;
        ForgetTab();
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
        ForgetTab();
        if (_history.Lines.Count == 0) {
            return;
        }

        if (_historyIndex < 0) {
            _historyIndex = _history.Lines.Count - 1;
        } else if (_historyIndex > 0) {
            _historyIndex--;
        }

        ApplyHistory();
    }

    public void HistoryNext() {
        ForgetTab();
        if (_historyIndex < 0) {
            return;
        }

        _historyIndex++;
        if (_historyIndex >= _history.Lines.Count) {
            _historyIndex = -1;
            _edit.Clear();
            return;
        }

        ApplyHistory();
    }

    public void ExecuteLine(string line) {
        if (string.IsNullOrWhiteSpace(line)) {
            return;
        }

        _edit.SetText(line.Trim());
        Submit();
    }

    public void Submit() {
        var line = InputLine.Trim();
        _edit.Clear();
        _historyIndex = -1;
        ForgetTab();
        if (line.Length == 0) {
            return;
        }

        _history.Record(line);
        PersistHistory?.Invoke();
        WriteLine("> " + line, DebugLogKind.Input);
        Registry.Execute(line, this);
        if (!PumpWorkExternally) {
            DrainWork();
        }
    }

    public void EnqueueWork(IDebugTerminalWork work) {
        _work = work;
        Progress.Begin(work.Label, work.Percent);
    }

    public bool TickWork() {
        if (_work is null) {
            return false;
        }

        Progress.Set(_work.Percent, _work.Label);
        var more = _work.Tick();
        Progress.Set(_work.Percent, _work.Label);
        if (more) {
            return true;
        }

        var line = _work.FinishLine;
        var kind = _work.FinishKind;
        _work = null;
        Progress.End();
        if (!string.IsNullOrWhiteSpace(line)) {
            WriteLine(line, kind);
        }

        return false;
    }

    public void DrainWork() {
        while (TickWork()) {
        }
    }

    private void ApplyHistory() {
        _edit.SetText(_history.Lines[_historyIndex]);
    }

    private bool TryCaretToken(out int start, out int length, out int index) {
        return DebugLineParser.TryTokenAtCaret(InputLine, Caret, out start, out length, out index);
    }

    /// <summary>
    ///     After Tab fills a token and adds a trailing space, further Tabs keep cycling that
    ///     token using the original stem instead of treating the space as a new argument.
    /// </summary>
    private bool TryTabTarget(out int start, out int length, out int index, out string query) {
        query = "";
        if (!TryCaretToken(out start, out length, out index)) {
            return false;
        }

        if (length == 0
            && index > 0
            && _tabStem is not null
            && _tabSlot == index - 1
            && Caret == InputLine.Length
            && InputLine.Length > 0
            && char.IsWhiteSpace(InputLine[^1])) {
            var spans = DebugLineParser.TokenSpans(InputLine);
            if ((uint)_tabSlot < (uint)spans.Count) {
                var span = spans[_tabSlot];
                start = span.Start;
                length = span.Length;
                index = _tabSlot;
                query = _tabStem;
                return true;
            }
        }

        query = length == 0 ? "" : InputLine.Substring(start, length);
        return true;
    }

    private IReadOnlyList<string> CompletionsAt(int index, string token) {
        if (index <= 0) {
            return token.Length == 0 ? [] : Registry.CompletionsFor(token);
        }

        var command = DebugLineParser.Tokenize(InputLine);
        var name = command.Count > 0 ? command[0] : "";
        return DebugArgCompleter.Completions(Registry, Runtime, name, token);
    }

    private IReadOnlyList<DebugCommandParam> CommandParams() {
        var tokens = DebugLineParser.Tokenize(InputLine);
        if (tokens.Count == 0 || !Registry.TryGet(tokens[0], out var def)) {
            return [];
        }

        return def.Params;
    }

    private IReadOnlyList<DebugCommandParam> PrefixSuggestedParams() {
        if (!TrySuggested(out var token, out var match, out _, out _)
            || !IsPrefix(token, match)
            || !Registry.TryGet(match, out var def)) {
            return [];
        }

        return def.Params;
    }

    private static bool IsPrefix(string token, string match) {
        return match.StartsWith(token, StringComparison.OrdinalIgnoreCase);
    }

    private bool TryFillPlaceholders() {
        var parms = CommandParams();
        if (!DebugCommandParams.HasTemplate(parms) || !TryCaretToken(out var start, out var length, out var index)) {
            return false;
        }

        var tokens = DebugLineParser.Tokenize(InputLine);
        if (tokens.Count == 0) {
            return false;
        }

        var token = length == 0 ? "" : InputLine.Substring(start, length);
        if (index == 0) {
            if (Caret != InputLine.Length || tokens.Count > 1) {
                return false;
            }
        } else if (length > 0 && !DebugCommandParams.IsPlaceholder(token, parms)) {
            return false;
        }

        var args = tokens.Skip(1).ToList();
        var filled = new List<string>(parms.Count);
        var changed = false;
        for (var i = 0; i < parms.Count; i++) {
            if (i < args.Count && args[i].Length > 0) {
                filled.Add(args[i]);
                continue;
            }

            filled.Add(parms[i].Name);
            if (i >= args.Count || !args[i].Equals(parms[i].Name, StringComparison.Ordinal)) {
                changed = true;
            }
        }

        for (var i = parms.Count; i < args.Count; i++) {
            filled.Add(args[i]);
        }

        if (!changed) {
            return false;
        }

        var line = tokens[0] + " " + string.Join(' ', filled);
        _edit.SetText(line);
        _historyIndex = -1;
        ForgetTab();
        var select = -1;
        for (var i = 0; i < filled.Count; i++) {
            if (i < parms.Count && parms[i].IsPlaceholder(filled[i])) {
                select = i;
                break;
            }
        }

        if (select >= 0) {
            var spans = DebugLineParser.TokenSpans(InputLine);
            var slot = select + 1;
            if ((uint)slot < (uint)spans.Count) {
                var span = spans[slot];
                _edit.SetCaret(span.Start + span.Length);
                _edit.SetCaret(span.Start, extend: true);
            }
        }

        return true;
    }

    private bool TryAcceptPlaceholderGhost() {
        var rest = RemainingPlaceholders;
        if (rest.Count == 0) {
            return false;
        }

        var prefix = InputLine.Length > 0 && !char.IsWhiteSpace(InputLine[^1]) ? " " : "";
        var extra = prefix + string.Join(' ', rest.Select(param => param.Name));
        var insertAt = InputLine.Length;
        ReplaceRange(insertAt, 0, extra);
        ForgetTab();
        var spans = DebugLineParser.TokenSpans(InputLine);
        var first = DebugLineParser.Tokenize(InputLine).Count - rest.Count;
        if ((uint)first < (uint)spans.Count) {
            var span = spans[first];
            _edit.SetCaret(span.Start + span.Length);
            _edit.SetCaret(span.Start, extend: true);
        }

        return true;
    }

    private bool IsPlaceholderToken(int index, string token) {
        if (index <= 0 || token.Length == 0) {
            return false;
        }

        return DebugCommandParams.IsPlaceholder(token, CommandParams());
    }

    private void ForgetTab() {
        _tabStem = null;
        _tabSlot = -1;
    }

    private bool TrySuggested(out string token, out string match, out int start, out int length) {
        token = "";
        match = "";
        if (!TryCaretToken(out start, out length, out var index) || Caret != start + length) {
            return false;
        }

        token = length == 0 ? "" : InputLine.Substring(start, length);
        string? found;
        if (index <= 0) {
            found = token.Length == 0 ? null : Registry.Suggest(token);
        } else {
            var command = DebugLineParser.Tokenize(InputLine);
            var name = command.Count > 0 ? command[0] : "";
            found = DebugArgCompleter.Suggest(Registry, Runtime, name, token);
        }

        if (found is null) {
            return false;
        }

        match = found;
        return true;
    }

    private void FinishToken(int start, int length, string name) {
        var after = start + length;
        var alreadySpaced = after < InputLine.Length && char.IsWhiteSpace(InputLine[after]);
        ReplaceRange(start, length, alreadySpaced ? name : name + " ");
    }

    private void ReplaceRange(int start, int length, string replacement) {
        _edit.ReplaceRange(start, length, replacement);
        _historyIndex = -1;
    }
}
