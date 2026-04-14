using System.Text.Json;
using System.Text.Json.Serialization;

namespace T1InvRec.Data.Replays;

/// <summary>
///     Local replay files: one JSON per match. Autos older than 30 days are deleted on load.
/// </summary>
public sealed class ReplayStore {
    private static readonly JsonSerializerOptions Json = new() {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ReplayStore(string folder) {
        Folder = folder;
    }

    public string Folder { get; }

    public static ReplayStore Open(string folder) {
        var store = new ReplayStore(folder);
        Directory.CreateDirectory(folder);
        store.PurgeExpired();
        return store;
    }

    public IReadOnlyList<ReplayRecord> List() {
        Directory.CreateDirectory(Folder);
        PurgeExpired();
        var rows = new List<ReplayRecord>();
        foreach (var path in Directory.EnumerateFiles(Folder, "*.json")) {
            if (path.EndsWith(".export.json", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            try {
                var replay = JsonSerializer.Deserialize<ReplayRecord>(File.ReadAllText(path), Json);
                if (replay is not null && !string.IsNullOrWhiteSpace(replay.Id)) {
                    rows.Add(replay);
                }
            } catch (JsonException) {
                // skip corrupt rows
            }
        }

        return rows.OrderByDescending(r => r.RecordedUtc).ToList();
    }

    public void Save(ReplayRecord replay) {
        Directory.CreateDirectory(Folder);
        if (string.IsNullOrWhiteSpace(replay.Id)) {
            replay.Id = Guid.NewGuid().ToString("N");
        }

        File.WriteAllText(PathFor(replay.Id), JsonSerializer.Serialize(replay, Json));
    }

    public void Delete(string id) {
        var path = PathFor(id);
        if (File.Exists(path)) {
            File.Delete(path);
        }
    }

    public string Export(ReplayRecord replay) {
        Directory.CreateDirectory(Folder);
        var path = Path.Combine(Folder, replay.Id + ".export.json");
        File.WriteAllText(path, JsonSerializer.Serialize(replay, Json));
        replay.Kept = true;
        Save(replay);
        return path;
    }

    public void PurgeExpired(DateTimeOffset? now = null) {
        var clock = now ?? DateTimeOffset.UtcNow;
        if (!Directory.Exists(Folder)) {
            return;
        }

        foreach (var path in Directory.EnumerateFiles(Folder, "*.json")) {
            if (path.EndsWith(".export.json", StringComparison.OrdinalIgnoreCase)) {
                continue;
            }

            try {
                var replay = JsonSerializer.Deserialize<ReplayRecord>(File.ReadAllText(path), Json);
                if (replay is not null && ReplayCatalog.Expired(replay, clock)) {
                    File.Delete(path);
                }
            } catch (JsonException) {
                // leave corrupt files
            }
        }
    }

    public void EnsureSamples() {
        var have = List().ToDictionary(r => r.Id, StringComparer.Ordinal);
        foreach (var replay in SampleSet(DateTimeOffset.UtcNow)) {
            if (!have.TryGetValue(replay.Id, out var existing)) {
                Save(replay);
                continue;
            }

            existing.Players = replay.Players;
            existing.OccupiedSlots = replay.OccupiedSlots;
            existing.MaxSlots = replay.MaxSlots;
            existing.Spectators = replay.Spectators;
            existing.SuperWeaponEvents = replay.SuperWeaponEvents;
            existing.MapId = replay.MapId;
            existing.Mode = replay.Mode;
            existing.HostName = replay.HostName;
            existing.HostClan = replay.HostClan;
            existing.LengthSeconds = replay.LengthSeconds;
            existing.Bookmarks ??= [];
            Save(existing);
        }
    }

    public static IReadOnlyList<ReplayRecord> SampleSet(DateTimeOffset now) {
        return [
            Make("sample-00", now.AddHours(-2), "sk_2v2_ridge", "skirmish", true, "2v2 Team Tactic", 730, 4, 4,
                "NightHawk", "Chaos Brotherhood", 3, false, false, "Annihilation", 1,
                Players(("NightHawk", "Chaos Brotherhood", "NAAF", 1, 7, 8), ("^ZeroLag^", "Chaos Brotherhood", "NAAF", 1, 7, 6),
                    ("Rook", "", "ACF", 2, 6, 2), ("Vex", "", "ACF", 2, 6, 4)),
                Events((42, "naaf_tempest"), (180, "acf_tsar"), (310, "naaf_antimatter"), (480, "acf_swarm"), (640, "ufo_event_horizon"))),
            Make("sample-01", now.AddHours(-8), "sk_1v1_dunes", "skirmish", false, "", 365, 2, 2,
                "Saleall", "WS-LS", 3, true, false, "Annihilation", 2,
                Players(("Saleall", "WS-LS", "NAAF", 1, 7, 5), ("Dust", "", "ACF", 2, 6, 3)),
                Events((90, "naaf_tempest"), (240, "acf_tsar"))),
            Make("sample-02", now.AddDays(-3), "sk_4v4_atoll", "custom", true, "4v4 All or Nothing", 1240, 8, 8,
                "^ZeroLag^", "Chaos Brotherhood", 3, true, true, "Annihilation", 1,
                Players(("^ZeroLag^", "Chaos Brotherhood", "NAAF", 1, 7, 9), ("NightHawk", "Chaos Brotherhood", "NAAF", 1, 7, 7),
                    ("Ivy", "", "NAAF", 1, 7, 4), ("Moss", "", "NAAF", 1, 7, 2),
                    ("Rook", "", "ACF", 2, 6, 6), ("Vex", "", "ACF", 2, 6, 5),
                    ("Kite", "", "UFO_Kethrani", 2, 6, 3), ("Null", "", "UFO_Kethrani", 2, 6, 1)),
                Events((120, "acf_swarm"), (400, "ufo_gravity_invertor"), (700, "naaf_antimatter"), (980, "ufo_event_horizon"))),
            Make("sample-03", now.AddDays(-10), "sk_3v3_delta", "lan", false, "", 540, 6, 6,
                "Pioneer", "", 2, false, true, "DestroyHq", -2,
                Players(("Pioneer", "", "ACF", 1, 6, 4), ("Gale", "", "ACF", 1, 6, 2), ("Hex", "", "ACF", 1, 6, 1),
                    ("Ion", "", "NAAF", 2, 7, 3), ("Brine", "", "NAAF", 2, 7, 2), ("Shoal", "", "NAAF", 2, 7, 0)),
                Events((200, "acf_tsar"), (410, "naaf_tempest"))),
            Make("sample-04", now.AddDays(-20), "sk_1v1_hilo", "campaign", true, "Hilo Bay night", 880, 2, 2,
                "Player", "", 1, false, false, "Annihilation", 1,
                Players(("Player", "", "NAAF", 1, 7, 3), ("CPU", "", "ACF", 2, 6, 0)),
                Events((300, "naaf_tempest"))),
            Make("sample-05", now.AddHours(-14), "sk_4v4_isthmus", "skirmish", false, "", 980, 8, 8,
                "Rook", "", 3, true, false, "Annihilation", 1,
                Players(("Rook", "", "ACF", 1, 6, 5), ("Vex", "", "ACF", 1, 6, 3), ("Hex", "", "ACF", 1, 6, 2), ("Gale", "", "ACF", 1, 6, 1),
                    ("Ion", "", "NAAF", 2, 7, 4), ("Brine", "", "NAAF", 2, 7, 3), ("Shoal", "", "NAAF", 2, 7, 2), ("Moss", "", "NAAF", 2, 7, 1)),
                Events((80, "acf_tsar"), (260, "naaf_antimatter"), (510, "acf_swarm"), (800, "naaf_tempest"))),
            Make("sample-06", now.AddHours(-22), "sk_2v2_harbor", "quick", true, "Harbor scramble", 410, 4, 4,
                "Ivy", "", 2, false, true, "CaptureHq", 3,
                Players(("Ivy", "", "NAAF", 1, 7, 4), ("Moss", "", "NAAF", 1, 7, 2),
                    ("Kite", "", "UFO_Kethrani", 2, 5, 3), ("Null", "", "UFO_Kethrani", 2, 5, 1)),
                Events((70, "ufo_gravity_invertor"), (220, "naaf_tempest"), (360, "ufo_event_horizon"))),
            Make("sample-07", now.AddDays(-1), "sk_1v1_dunes", "speedrun", true, "Dunes WR attempt", 255, 2, 2,
                "Player", "", 0, false, false, "Annihilation", 5,
                Players(("Player", "", "NAAF", 1, 7, 6), ("CPU", "", "ACF", 2, 6, 0)),
                Events()),
            Make("sample-08", now.AddDays(-4), "sk_3v3_basin", "skirmish", false, "", 670, 6, 6,
                "Gale", "WS-LS", 3, true, false, "Annihilation", 1,
                Players(("Gale", "WS-LS", "ACF", 1, 6, 4), ("Hex", "", "ACF", 1, 6, 2), ("Rook", "", "ACF", 1, 6, 5),
                    ("NightHawk", "", "NAAF", 2, 7, 7), ("Ivy", "", "NAAF", 2, 7, 3), ("Moss", "", "NAAF", 2, 7, 1)),
                Events((150, "acf_tsar"), (340, "naaf_antimatter"), (520, "acf_swarm"))),
            Make("sample-09", now.AddDays(-5), "sk_2v2_ridge", "lan", false, "", 500, 3, 4,
                "Vex", "", 1, false, false, "DestroyHq", -1,
                Players(("Vex", "", "ACF", 1, 6, 3), ("Hex", "", "ACF", 1, 6, 1), ("Ion", "", "NAAF", 2, 7, 2)),
                Events((180, "acf_tsar"))),
            Make("sample-10", now.AddDays(-6), "sk_1v1_hilo", "skirmish", false, "", 290, 2, 2,
                "Dust", "", 3, true, true, "Annihilation", 2,
                Players(("Dust", "", "ACF", 1, 6, 2), ("Saleall", "WS-LS", "NAAF", 2, 7, 5)),
                Events((60, "acf_swarm"), (200, "naaf_tempest"))),
            Make("sample-11", now.AddDays(-7), "sk_4v4_atoll", "custom", true, "FFA coral", 860, 8, 8,
                "Null", "", 3, false, false, "Annihilation", 1,
                Players(("Null", "", "UFO_Kethrani", 1, 5, 2), ("Kite", "", "UFO_Kethrani", 2, 3, 2),
                    ("Rook", "", "ACF", 3, 6, 4), ("Vex", "", "ACF", 4, 4, 3),
                    ("NightHawk", "", "NAAF", 5, 7, 8), ("Ivy", "", "NAAF", 6, 1, 3),
                    ("Pioneer", "", "ACF", 7, 2, 4), ("Shoal", "", "NAAF", 8, 0, 1)),
                Events((90, "ufo_event_horizon"), (240, "acf_tsar"), (410, "naaf_antimatter"), (600, "ufo_gravity_invertor"), (740, "acf_swarm"))),
            Make("sample-12", now.AddDays(-8), "sk_2v2_harbor", "skirmish", false, "", 455, 4, 4,
                "Moss", "", 2, true, false, "Annihilation", 1,
                Players(("Moss", "", "NAAF", 1, 7, 2), ("Ivy", "", "NAAF", 1, 7, 3),
                    ("Gale", "", "ACF", 2, 6, 2), ("Hex", "", "ACF", 2, 6, 1)),
                Events((110, "naaf_tempest"), (300, "acf_tsar"))),
            Make("sample-13", now.AddDays(-9), "sk_3v3_delta", "custom", true, "River night", 720, 6, 6,
                "Brine", "", 3, false, true, "CaptureHq", -3,
                Players(("Brine", "", "NAAF", 1, 7, 3), ("Shoal", "", "NAAF", 1, 7, 2), ("Ion", "", "NAAF", 1, 7, 4),
                    ("Kite", "", "UFO_Kethrani", 2, 5, 3), ("Null", "", "UFO_Kethrani", 2, 5, 2), ("Vex", "", "UFO_Kethrani", 2, 5, 1)),
                Events((160, "ufo_gravity_invertor"), (380, "naaf_antimatter"), (590, "ufo_event_horizon"))),
            Make("sample-14", now.AddDays(-11), "sk_1v1_dunes", "campaign", false, "", 610, 2, 2,
                "Player", "", 1, false, false, "Annihilation", 1,
                Players(("Player", "", "ACF", 1, 6, 2), ("CPU", "", "NAAF", 2, 7, 0)),
                Events((240, "acf_tsar"))),
            Make("sample-15", now.AddDays(-12), "sk_4v4_isthmus", "lan", true, "Isthmus 8", 1100, 8, 8,
                "NightHawk", "Chaos Brotherhood", 3, true, true, "Annihilation", 2,
                Players(("NightHawk", "Chaos Brotherhood", "NAAF", 1, 7, 8), ("^ZeroLag^", "Chaos Brotherhood", "NAAF", 1, 7, 6),
                    ("Ivy", "", "NAAF", 1, 7, 4), ("Moss", "", "NAAF", 1, 7, 2),
                    ("Rook", "", "ACF", 2, 6, 5), ("Vex", "", "ACF", 2, 6, 4),
                    ("Gale", "", "ACF", 2, 6, 3), ("Hex", "", "ACF", 2, 6, 2)),
                Events((100, "naaf_tempest"), (280, "acf_tsar"), (460, "naaf_antimatter"), (700, "acf_swarm"), (920, "naaf_tempest"))),
            Make("sample-16", now.AddDays(-13), "sk_2v2_ridge", "quick", false, "", 330, 4, 4,
                "Hex", "", 0, false, false, "DestroyHq", 4,
                Players(("Hex", "", "ACF", 1, 6, 2), ("Gale", "", "ACF", 1, 6, 1),
                    ("Shoal", "", "NAAF", 2, 7, 2), ("Brine", "", "NAAF", 2, 7, 1)),
                Events((90, "acf_tsar"))),
            Make("sample-17", now.AddDays(-15), "sk_3v3_basin", "custom", false, "", 800, 6, 6,
                "Kite", "", 2, true, false, "Annihilation", 1,
                Players(("Kite", "", "UFO_Kethrani", 1, 5, 3), ("Null", "", "UFO_Kethrani", 1, 5, 2),
                    ("Rook", "", "ACF", 2, 6, 4), ("Vex", "", "ACF", 2, 6, 3),
                    ("Pioneer", "", "NAAF", 3, 4, 2), ("Gale", "", "NAAF", 3, 4, 2)),
                Events((200, "ufo_gravity_invertor"), (440, "acf_swarm"), (660, "ufo_event_horizon"))),
            Make("sample-18", now.AddDays(-16), "sk_1v1_hilo", "speedrun", true, "Hilo gold", 198, 2, 2,
                "Player", "", 3, false, false, "Annihilation", 5,
                Players(("Player", "", "NAAF", 1, 7, 9), ("CPU", "", "ACF", 2, 6, 0)),
                Events((40, "naaf_tempest"), (120, "naaf_antimatter"))),
            Make("sample-19", now.AddDays(-18), "sk_2v2_harbor", "custom", false, "", 615, 4, 4,
                "Saleall", "WS-LS", 3, true, true, "Annihilation", -4,
                Players(("Saleall", "WS-LS", "NAAF", 1, 7, 5), ("Dust", "", "NAAF", 1, 7, 3),
                    ("Rook", "", "ACF", 2, 6, 4), ("Hex", "", "ACF", 2, 6, 2)),
                Events((130, "naaf_tempest"), (290, "acf_tsar"), (470, "naaf_antimatter"))),
            Make("sample-20", now.AddDays(-2), "sk_4v4_atoll", "skirmish", true, "Atoll 1v1", 440, 2, 8,
                "Saleall", "WS-LS", 3, false, false, "Annihilation", 1,
                Players(("Saleall", "WS-LS", "NAAF", 1, 7, 5), ("Rook", "", "ACF", 2, 6, 4)),
                Events((80, "naaf_tempest"), (220, "acf_tsar"))),
            Make("sample-21", now.AddHours(-6), "sk_4v4_isthmus", "custom", true, "All-nighter", 11047, 6, 8,
                "NightHawk", "Chaos Brotherhood", 3, true, true, "Annihilation", 1,
                Players(("NightHawk", "Chaos Brotherhood", "NAAF", 1, 7, 8), ("^ZeroLag^", "Chaos Brotherhood", "NAAF", 1, 7, 6),
                    ("Ivy", "", "NAAF", 1, 7, 4),
                    ("Rook", "", "ACF", 2, 6, 5), ("Vex", "", "ACF", 2, 6, 4), ("Hex", "", "ACF", 2, 6, 2)),
                Events((1840, "naaf_tempest"), (3600, "acf_tsar"), (5420, "naaf_antimatter"),
                    (7200, "acf_swarm"), (9010, "ufo_gravity_invertor"), (10440, "ufo_event_horizon")))
        ];
    }

    private string PathFor(string id) {
        return Path.Combine(Folder, id + ".json");
    }

    private static ReplayRecord Make(
        string id,
        DateTimeOffset when,
        string mapId,
        string mode,
        bool kept,
        string suffix,
        int length,
        int occupied,
        int max,
        string host,
        string clan,
        int sw,
        bool crates,
        bool repair,
        string victory,
        int speed,
        List<ReplayPlayer> players,
        List<ReplaySwEvent> events) {
        return new ReplayRecord {
            Id = id,
            RecordedUtc = when,
            Kept = kept,
            TitleSuffix = suffix,
            MapId = mapId,
            Mode = mode,
            LengthSeconds = length,
            OccupiedSlots = occupied,
            MaxSlots = max,
            Spectators = Math.Clamp(SpectatorHint(id, mode), 0, ReplayCensus.MaxSpectators),
            HostName = host,
            HostClan = clan,
            SuperWeapons = sw,
            SupplyCrates = crates,
            CommandCenterRepair = repair,
            Victory = victory,
            GameSpeed = speed,
            Players = players,
            SuperWeaponEvents = events
        };
    }

    private static int SpectatorHint(string id, string mode) {
        var key = (mode ?? "").Trim().ToLowerInvariant();
        if (key is "campaign" or "speedrun") {
            return 0;
        }

        var mix = 0;
        foreach (var c in id ?? "") {
            mix = mix * 31 + c;
        }

        mix = mix == int.MinValue ? 1 : Math.Abs(mix);
        return key is "custom" or "lan" ? 1 + mix % 3 : mix % 2;
    }

    private static List<ReplayPlayer> Players(params (string Name, string Clan, string Faction, int Team, int Color, int Rank)[] rows) {
        return rows.Select((r, i) => new ReplayPlayer {
            Name = r.Name,
            Clan = r.Clan,
            Faction = r.Faction,
            Team = r.Team,
            ColorIndex = r.Color,
            RankLevel = r.Rank,
            Position = i + 1
        }).ToList();
    }

    private static List<ReplaySwEvent> Events(params (int Time, string Id)[] rows) {
        return rows.Select(r => new ReplaySwEvent { TimeSeconds = r.Time, WeaponId = r.Id }).ToList();
    }
}
