using System.Text.Json;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Persists debug-terminal command history to <c>config/platform/debug_terminal_history.json</c>.
/// </summary>
public sealed class DebugCommandHistoryStore {
    public const string RelativePath = "config/platform/debug_terminal_history.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public DebugCommandHistoryState State { get; set; } = new();

    public static DebugCommandHistoryStore LoadOrCreate(string? hintRoot = null) {
        var store = new DebugCommandHistoryStore();
        var path = ResolvePath(hintRoot);
        store._path = path;
        if (!File.Exists(path)) {
            return store;
        }

        try {
            var loaded = JsonSerializer.Deserialize<DebugCommandHistoryState>(File.ReadAllText(path), JsonOptions);
            if (loaded is not null) {
                store.State = loaded;
            }
        } catch (JsonException) {
        }

        return store;
    }

    public void CopyFrom(DebugCommandHistory history) {
        State = new DebugCommandHistoryState {
            Lines = history.Lines.ToList(),
            FamilyUses = history.FamilyUses.ToDictionary(
                pair => pair.Key,
                pair => pair.Value,
                StringComparer.OrdinalIgnoreCase)
        };
    }

    public void Save() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(State, JsonOptions));
    }

    internal static string ResolvePath(string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(hintRoot)) {
            return Path.Combine(hintRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "debug_terminal_history.json");
    }
}

public sealed class DebugCommandHistoryState {
    public List<string> Lines { get; set; } = [];
    public Dictionary<string, int> FamilyUses { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
