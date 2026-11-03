namespace T1InvRec.Data.Debug;

/// <summary>
///     Up-arrow command list with a bash/PowerShell-sized cap. When full, drops the
///     least-used command family first so a frequently typed command (any parameters)
///     keeps its lines longer than one-offs.
/// </summary>
public sealed class DebugCommandHistory {
    /// <summary>bash HISTSIZE is often 1000; PowerShell defaults to 4096. 2048 is a long local file.</summary>
    public const int DefaultMaxEntries = 2048;

    private readonly List<string> _lines = [];
    private readonly Dictionary<string, int> _familyUses = new(StringComparer.OrdinalIgnoreCase);
    private readonly int _maxEntries;
    private readonly DebugCommandRegistry? _registry;

    public DebugCommandHistory(int maxEntries = DefaultMaxEntries, DebugCommandRegistry? registry = null) {
        _maxEntries = Math.Max(1, maxEntries);
        _registry = registry;
    }

    public int MaxEntries => _maxEntries;
    public IReadOnlyList<string> Lines => _lines;
    public IReadOnlyDictionary<string, int> FamilyUses => _familyUses;

    public string CommandKey(string line) {
        var tokens = DebugLineParser.Tokenize(line);
        if (tokens.Count == 0) {
            return "";
        }

        var token = tokens[0];
        return _registry is not null && _registry.TryGet(token, out var def) ? def.Name : token;
    }

    public void Record(string line) {
        line = line.Trim();
        if (line.Length == 0) {
            return;
        }

        var key = CommandKey(line);
        _familyUses[key] = _familyUses.GetValueOrDefault(key) + 1;
        if (_lines.Count > 0 && string.Equals(_lines[^1], line, StringComparison.Ordinal)) {
            return;
        }

        _lines.Add(line);
        Trim();
    }

    public void Clear() {
        _lines.Clear();
        _familyUses.Clear();
    }

    public void Load(IEnumerable<string>? lines, IReadOnlyDictionary<string, int>? familyUses = null) {
        _lines.Clear();
        _familyUses.Clear();
        if (lines is not null) {
            foreach (var raw in lines) {
                if (string.IsNullOrWhiteSpace(raw)) {
                    continue;
                }

                _lines.Add(raw.Trim());
            }
        }

        if (familyUses is not null) {
            foreach (var pair in familyUses) {
                if (!string.IsNullOrWhiteSpace(pair.Key) && pair.Value > 0) {
                    _familyUses[pair.Key] = pair.Value;
                }
            }
        }

        foreach (var line in _lines) {
            var key = CommandKey(line);
            var fromLines = 0;
            foreach (var other in _lines) {
                if (string.Equals(CommandKey(other), key, StringComparison.OrdinalIgnoreCase)) {
                    fromLines++;
                }
            }

            if (!_familyUses.TryGetValue(key, out var stored) || stored < fromLines) {
                _familyUses[key] = fromLines;
            }
        }

        Trim();
    }

    private void Trim() {
        while (_lines.Count > _maxEntries) {
            var drop = IndexToEvict();
            _lines.RemoveAt(drop);
        }
    }

    private int IndexToEvict() {
        var best = 0;
        var bestUses = int.MaxValue;
        for (var i = 0; i < _lines.Count; i++) {
            var uses = _familyUses.GetValueOrDefault(CommandKey(_lines[i]));
            if (uses < bestUses) {
                best = i;
                bestUses = uses;
            }
        }

        return best;
    }
}
