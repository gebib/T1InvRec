using System.Text.Json;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Persists studio profiler session flags to <c>config/platform/debug_prefs.json</c>.
/// </summary>
public sealed class DebugSessionPrefsStore {
    public const string RelativePath = "config/platform/debug_prefs.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public DebugSessionPrefs Prefs { get; set; } = new();

    public bool CreatedNew { get; private set; }

    public static DebugSessionPrefsStore LoadOrCreate(string? hintRoot = null) {
        var store = new DebugSessionPrefsStore();
        var path = ResolvePath(hintRoot);
        store._path = path;
        if (File.Exists(path)) {
            try {
                var loaded = JsonSerializer.Deserialize<DebugSessionPrefs>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null) {
                    store.Prefs = loaded;
                }
            } catch (JsonException) {
                store.CreatedNew = true;
            }
        } else {
            store.CreatedNew = true;
        }

        return store;
    }

    public void Save() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(Prefs, JsonOptions));
    }

    public void Reset() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        if (File.Exists(_path)) {
            File.Delete(_path);
        }

        Prefs = new DebugSessionPrefs();
        CreatedNew = true;
    }

    internal static string ResolvePath(string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(hintRoot)) {
            return Path.Combine(hintRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "debug_prefs.json");
    }
}
