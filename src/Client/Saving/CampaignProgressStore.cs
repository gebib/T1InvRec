using System.Text.Json;
using T1InvRec.Data.Campaign;

namespace T1InvRec.Client.Saving;

/// <summary>
///     Local campaign progress and story unlock flags. Survives restart; full saves wait until PT-14.
/// </summary>
public sealed class CampaignProgressStore {
    public const string RelativePath = "config/platform/campaign_progress.json";

    private static readonly JsonSerializerOptions JsonOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private string _path = "";

    public CampaignFlags Flags { get; set; } = new();

    public bool UnlockCampaigns {
        get => Flags.UnlockAll;
        set => Flags.UnlockAll = value;
    }

    public static CampaignProgressStore LoadOrCreate(string? hintRoot = null) {
        var store = new CampaignProgressStore();
        var path = ResolvePath(hintRoot);
        store._path = path;
        if (File.Exists(path)) {
            try {
                var loaded = JsonSerializer.Deserialize<CampaignProgressDto>(File.ReadAllText(path), JsonOptions);
                if (loaded is not null) {
                    store.Flags = loaded.ToFlags();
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
        var json = JsonSerializer.Serialize(CampaignProgressDto.From(Flags), JsonOptions);
        File.WriteAllText(_path, json);
    }

    public void SetUnlockCampaigns(bool on) {
        Flags.UnlockAll = on;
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
        public bool UnlockSpeedrun { get; set; }
        public bool NaafM1 { get; set; }
        public bool NaafM2 { get; set; }
        public bool AcfM1 { get; set; }
        public bool AcfM2 { get; set; }
        public bool UfoM1 { get; set; }
        public bool UfoM2 { get; set; }
        public bool SpeedrunOptIn { get; set; }

        public CampaignFlags ToFlags() {
            return new CampaignFlags {
                UnlockAll = UnlockCampaigns,
                UnlockSpeedrun = UnlockSpeedrun,
                NaafM1 = NaafM1,
                NaafM2 = NaafM2,
                AcfM1 = AcfM1,
                AcfM2 = AcfM2,
                UfoM1 = UfoM1,
                UfoM2 = UfoM2,
                SpeedrunOptIn = SpeedrunOptIn
            };
        }

        public static CampaignProgressDto From(CampaignFlags flags) {
            return new CampaignProgressDto {
                UnlockCampaigns = flags.UnlockAll,
                UnlockSpeedrun = flags.UnlockSpeedrun,
                NaafM1 = flags.NaafM1,
                NaafM2 = flags.NaafM2,
                AcfM1 = flags.AcfM1,
                AcfM2 = flags.AcfM2,
                UfoM1 = flags.UfoM1,
                UfoM2 = flags.UfoM2,
                SpeedrunOptIn = flags.SpeedrunOptIn
            };
        }
    }
}
