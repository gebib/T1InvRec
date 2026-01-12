namespace T1InvRec.Data.Debug;

public sealed class DebugCommandDefinition {
    public required string Name { get; init; }
    public required string Usage { get; init; }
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

    public void PrintCommand(string name, string usage) {
        Print(name + "\t" + usage, DebugLogKind.Command);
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

    public void Register(string name, string usage, string group, Action<DebugCommandContext> execute, params string[] aliases) {
        if (string.IsNullOrWhiteSpace(name)) {
            throw new ArgumentException("Command name is required.", nameof(name));
        }

        var def = new DebugCommandDefinition {
            Name = name.Trim(),
            Usage = usage,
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
        }
    }

    /// <summary>
    ///     Command names and aliases that start with <paramref name="prefix"/>, canonical names first.
    /// </summary>
    public IReadOnlyList<string> CompletionsFor(string prefix) {
        if (string.IsNullOrEmpty(prefix)) {
            return [];
        }

        var canonical = new List<string>();
        var aliases = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var command in Commands) {
            if (command.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && seen.Add(command.Name)) {
                canonical.Add(command.Name);
            }
        }

        foreach (var key in _commands.Keys) {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && seen.Add(key)) {
                aliases.Add(key);
            }
        }

        canonical.Sort(StringComparer.OrdinalIgnoreCase);
        aliases.Sort(StringComparer.OrdinalIgnoreCase);
        if (aliases.Count == 0) {
            return canonical;
        }

        canonical.AddRange(aliases);
        return canonical;
    }

    public string? Suggest(string prefix) {
        var matches = CompletionsFor(prefix);
        return matches.Count == 0 ? null : matches[0];
    }
}
