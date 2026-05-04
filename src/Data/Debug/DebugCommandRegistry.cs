namespace T1InvRec.Data.Debug;

public sealed class DebugCommandDefinition {
    public required string Name { get; init; }
    public required string Usage { get; init; }
    public required string Summary { get; init; }
    public required string Group { get; init; }
    public required Action<DebugCommandContext> Execute { get; init; }
}

public sealed class DebugCommandContext {
    public required DebugTerminalSession Session { get; init; }
    public required IReadOnlyList<string> Tokens { get; init; }
    public required string Raw { get; init; }

    public DebugCommandRegistry Registry => Session.Registry;
    public DebugRuntimeState Runtime => Session.Runtime;
    public string Name => Tokens.Count > 0 ? Tokens[0] : "";
    public IReadOnlyList<string> Args => Tokens.Count <= 1 ? [] : Tokens.Skip(1).ToArray();

    public void Print(string line, DebugLogKind kind = DebugLogKind.Output) {
        Session.WriteLine(line, kind);
    }

    public void PrintBanner(string line) {
        Print(line, DebugLogKind.Banner);
    }

    public void PrintGroup(string line) {
        Print(line, DebugLogKind.Group);
    }

    public void PrintCommand(string name, string usage, string? summary = null) {
        var detail = string.IsNullOrWhiteSpace(summary) ? usage : usage + "  —  " + summary;
        Print(name + "\t" + detail, DebugLogKind.Command);
    }

    public void PrintError(string line) {
        Session.WriteError(line);
    }

    public bool RequireMatch(string feature) {
        if (Runtime.InMatch) {
            return true;
        }

        PrintError($"{feature}: needs a match");
        return false;
    }

    public void NotImplementedYet(string feature) {
        PrintError($"{feature}: not implemented yet");
    }
}

/// <summary>
///     Name → handler map. Modules call <see cref="Register" />; Game1 must not switch on command names.
///     Later systems may overwrite a stub with a real handler.
/// </summary>
public sealed class DebugCommandRegistry {
    private readonly Dictionary<string, DebugCommandDefinition> _commands = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<DebugCommandDefinition> Commands {
        get {
            var seen = new HashSet<DebugCommandDefinition>();
            var list = new List<DebugCommandDefinition>();
            foreach (var command in _commands.Values) {
                if (seen.Add(command)) {
                    list.Add(command);
                }
            }

            return list;
        }
    }

    public void Register(string name, string usage, string summary, string group, Action<DebugCommandContext> execute, params string[] aliases) {
        if (string.IsNullOrWhiteSpace(name)) {
            throw new ArgumentException("Command name is required.", nameof(name));
        }

        var def = new DebugCommandDefinition {
            Name = name.Trim(),
            Usage = usage,
            Summary = summary ?? "",
            Group = group,
            Execute = execute
        };
        _commands[name.Trim()] = def;
        foreach (var alias in aliases) {
            if (!string.IsNullOrWhiteSpace(alias)) {
                _commands[alias.Trim()] = def;
            }
        }
    }

    public bool TryGet(string name, out DebugCommandDefinition command) {
        return _commands.TryGetValue(name, out command!);
    }

    public void Execute(string line, DebugTerminalSession session) {
        var tokens = DebugLineParser.Tokenize(line);
        if (tokens.Count == 0) {
            return;
        }

        var name = tokens[0];
        if (!_commands.TryGetValue(name, out var command)) {
            session.WriteError($"unknown command: {name}");
            return;
        }

        var ctx = new DebugCommandContext {
            Session = session,
            Tokens = tokens,
            Raw = line
        };

        try {
            command.Execute(ctx);
        } catch (Exception ex) {
            session.WriteError("error: " + ex.Message);
            return;
        }

        session.Runtime.PersistSession?.Invoke();
    }

    /// <summary>
    ///     Best command names for <paramref name="query"/>. Prefix matches stay first and exclusive
    ///     when any exist; otherwise word-segment, substring, then subsequence.
    ///     Canonical names sort ahead of aliases at the same rank.
    /// </summary>
    public IReadOnlyList<string> CompletionsFor(string query) {
        return RankedMatches(query).ConvertAll(hit => hit.Name);
    }

    public string? Suggest(string query) {
        var matches = RankedMatches(query);
        return matches.Count == 0 ? null : matches[0].Name;
    }

    private List<RankedHit> RankedMatches(string query) {
        if (string.IsNullOrEmpty(query)) {
            return [];
        }

        var hits = new List<RankedHit>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in _commands) {
            if (!seen.Add(pair.Key) || !DebugCommandMatch.TryScore(query, pair.Key, out var kind, out var index)) {
                continue;
            }

            var canonical = string.Equals(pair.Key, pair.Value.Name, StringComparison.OrdinalIgnoreCase);
            hits.Add(new RankedHit(pair.Key, kind, index, pair.Key.Length, canonical ? 0 : 1));
        }

        if (hits.Count == 0) {
            return hits;
        }

        var bestKind = hits.Min(hit => hit.Kind);
        hits.RemoveAll(hit => hit.Kind != bestKind);
        hits.Sort();
        return hits;
    }

    private readonly record struct RankedHit(string Name, int Kind, int Index, int Length, int Alias) : IComparable<RankedHit> {
        public int CompareTo(RankedHit other) {
            var kind = Kind.CompareTo(other.Kind);
            if (kind != 0) {
                return kind;
            }

            var index = Index.CompareTo(other.Index);
            if (index != 0) {
                return index;
            }

            var length = Length.CompareTo(other.Length);
            if (length != 0) {
                return length;
            }

            var alias = Alias.CompareTo(other.Alias);
            return alias != 0 ? alias : string.Compare(Name, other.Name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
