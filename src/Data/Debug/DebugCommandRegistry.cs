namespace T1InvRec.Data.Debug;

public sealed class DebugCommandDefinition {
    public required string Name { get; init; }
    public required string Usage { get; init; }
    public required string Summary { get; init; }
    public required string Group { get; init; }
    public required Action<DebugCommandContext> Execute { get; init; }
    public DebugCommandAudience Audience { get; init; } = DebugCommandAudience.Developer;
    public IReadOnlyList<DebugCommandParam> Params { get; init; } = [];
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
    ///     Commands with parameters: write usage as <c>name &lt;required&gt; [optional]</c>.
    ///     Tab fills camelCase placeholders (including single-arg commands); leftover names bind to defaults.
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
        Register(name, usage, summary, group, DebugCommandAudience.Developer, execute, aliases);
    }

    public void RegisterPlayer(string name, string usage, string summary, string group, Action<DebugCommandContext> execute, params string[] aliases) {
        Register(name, usage, summary, group, DebugCommandAudience.Player, execute, aliases);
    }

    public void Register(
        string name,
        string usage,
        string summary,
        string group,
        DebugCommandAudience audience,
        Action<DebugCommandContext> execute,
        params string[] aliases) {
        if (string.IsNullOrWhiteSpace(name)) {
            throw new ArgumentException("Command name is required.", nameof(name));
        }

        var def = new DebugCommandDefinition {
            Name = name.Trim(),
            Usage = usage,
            Summary = summary ?? "",
            Group = group,
            Audience = audience,
            Execute = execute,
            Params = DebugCommandParams.FromUsage(usage)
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

        if (DebugCommandParams.HasTemplate(command.Params)) {
            tokens = DebugCommandParams.Bind(tokens, command.Params);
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
    ///     Best canonical command names for <paramref name="query"/>. Prefix matches stay first
    ///     and exclusive when any exist; otherwise word-segment, substring, then subsequence.
    ///     Alias keys score, but the returned name is always the canonical command.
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

        var best = new Dictionary<string, RankedHit>(StringComparer.OrdinalIgnoreCase);
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in _commands) {
            if (!seenKeys.Add(pair.Key) || !DebugCommandMatch.TryScore(query, pair.Key, out var kind, out var index)) {
                continue;
            }

            var name = pair.Value.Name;
            var hit = new RankedHit(name, kind, index, name.Length, 0);
            if (!best.TryGetValue(name, out var prev) || hit.CompareTo(prev) < 0) {
                best[name] = hit;
            }
        }

        if (best.Count == 0) {
            return [];
        }

        var hits = best.Values.ToList();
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
