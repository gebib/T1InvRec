using System.Text.Json;
using T1InvRec.Data.Hardware;

namespace T1InvRec.Client.Saving;

/// <summary>
///     Last collected hardware profile plus the studio rank for this machine.
///     Compared at boot; a fingerprint change requests a new rank.
/// </summary>
public sealed class HardwareProfileStore {
    public const string RelativePath = "config/platform/hardware_profile.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public SystemRankResult Snapshot { get; set; } = new();

    public static HardwareProfileStore LoadOrCreate(string? hintRoot = null) {
        var store = new HardwareProfileStore();
        store._path = ResolvePath(hintRoot);
        if (File.Exists(store._path)) {
            try {
                var loaded = JsonSerializer.Deserialize<SystemRankResult>(File.ReadAllText(store._path), JsonOptions);
                if (loaded is not null) {
                    store.Snapshot = loaded;
                }
            } catch (JsonException) {
            }
        }

        return store;
    }

    public void Save() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(Snapshot, JsonOptions));
    }

    public bool Matches(HardwareProfile live) {
        return live.SameAs(Snapshot.ToProfile())
               && !string.IsNullOrWhiteSpace(Snapshot.Tag);
    }

    public void Remember(SystemRankResult result) {
        Snapshot = result;
        Save();
    }

    private static string ResolvePath(string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(hintRoot)) {
            return Path.Combine(hintRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "hardware_profile.json");
    }
}
