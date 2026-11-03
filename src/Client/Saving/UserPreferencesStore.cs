using System.Text.Json;
using T1InvRec.Data.Prefs;

namespace T1InvRec.Client.Saving;

/// <summary>
///     Persisted player preferences (language, audio, graphics, fog).
/// </summary>
public sealed class UserPreferencesStore {
    public const string RelativePath = "config/platform/user_prefs.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public UserPrefs Prefs { get; set; } = new();

    public bool CreatedNew { get; private set; }

    public static UserPreferencesStore LoadOrCreate(string? hintRoot = null) {
        var store = new UserPreferencesStore();
        var path = ResolvePath(hintRoot);
        store._path = path;
        if (File.Exists(path)) {
            try {
                var loaded = JsonSerializer.Deserialize<UserPrefs>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null) {
                    store.Prefs = loaded;
                    if (store.Prefs.MigrateLegacyMaxAudioSliders()) {
                        store.Save();
                    }
                }
            } catch (JsonException) {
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

    public void ResetToDefaults() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        if (File.Exists(_path)) {
            File.Delete(_path);
        }

        Prefs = new UserPrefs();
        CreatedNew = true;
        Save();
    }

    private static string ResolvePath(string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(hintRoot)) {
            return Path.Combine(hintRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "user_prefs.json");
    }
}
