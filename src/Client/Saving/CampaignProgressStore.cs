using System.Text.Json;

namespace T1InvRec.Client.Saving;

/// <summary>
///     Local campaign progress. <see cref="UnlockCampaigns" /> is the PT-04 debug bypass for emblem locks.
/// </summary>
public sealed class CampaignProgressStore {
    public const string RelativePath = "config/platform/campaign_progress.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public bool UnlockCampaigns { get; set; }

    public static CampaignProgressStore LoadOrCreate(string? hintRoot = null) {
        var store = new CampaignProgressStore();
        var path = ResolvePath(hintRoot);
        store._path = path;
        if (File.Exists(path)) {
            try {
                var loaded = JsonSerializer.Deserialize<CampaignProgressDto>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null) {
                    store.UnlockCampaigns = loaded.UnlockCampaigns;
                }
            } catch (JsonException) {
                // Keep defaults; next Save rewrites a valid file.
            }
        }

        return store;
    }

    public void Save() {
        if (string.IsNullOrEmpty(_path)) {
            _path = ResolvePath(null);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var json = JsonSerializer.Serialize(new CampaignProgressDto { UnlockCampaigns = UnlockCampaigns }, JsonOptions);
        File.WriteAllText(_path, json);
    }

    public void SetUnlockCampaigns(bool on) {
        UnlockCampaigns = on;
        Save();
    }

    private static string ResolvePath(string? hintRoot) {
        if (!string.IsNullOrWhiteSpace(hintRoot)) {
            return Path.Combine(hintRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "campaign_progress.json");
    }

    private sealed class CampaignProgressDto {
        public bool UnlockCampaigns { get; set; }
    }
}
