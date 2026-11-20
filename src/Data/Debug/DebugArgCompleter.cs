using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
    ///     Argument autofill for studio commands. Candidates come from in-memory catalogs
///     (commands, maps, units, missions, screens) so typing never waits on disk.
/// </summary>
public static class DebugArgCompleter {
    public const int MaxHits = 48;

    public static readonly string[] Toggles = ["true", "false", "on", "off"];
    public static readonly string[] CycleTokens = ["cycle", "cycling", "rotate"];
    public static readonly string[] Resources = ["credits", "ore", "power"];
    public static readonly string[] Screens = [
        "single", "campaign", "skirmish", "speedrun", "mp", "multiplayer", "custom",
        "profile", "ranked", "quick", "replays", "options", "settings", "credits",
        "intel", "wall", "wof", "crisp", "first"
    ];

    public static IReadOnlyList<string> Completions(
        DebugCommandRegistry registry,
        DebugRuntimeState runtime,
        string commandToken,
        string argQuery) {
        var items = Candidates(registry, runtime, commandToken, argQuery);
        var hits = Rank(argQuery, items);
        if (hits.Count == 0 && LooksLikeAssetQuery(argQuery)) {
            hits = Rank(argQuery, AllAssets(runtime));
        }

        return hits;
    }

    public static string? Suggest(
        DebugCommandRegistry registry,
        DebugRuntimeState runtime,
        string commandToken,
        string argQuery) {
        if (argQuery.Length == 0) {
            return null;
        }

        var hits = Completions(registry, runtime, commandToken, argQuery);
        return hits.Count == 0 ? null : hits[0];
    }

    private static List<CompleteItem> Candidates(
        DebugCommandRegistry registry,
        DebugRuntimeState runtime,
        string commandToken,
        string argQuery) {
        var name = commandToken;
        if (registry.TryGet(commandToken, out var def)) {
            name = def.Name;
        }

        return name.ToLowerInvariant() switch {
            "goto" => Named(Screens),
            "complete_mission" => Named(DebugAssetIndex.FromRuntime(runtime).Missions),
            "set_rank" => Ranks(),
            "spawn" => SpawnDefs(runtime),
            "give" => Named(Resources),
            "time_of_day" => TimeOfDayArgs(),
            "auto_skirmish" => AutoSkirmish(runtime),
            "net" => Named(["status", "hash"]),
            "render" => Named(["lod", "bounds", "facings"]),
            "audio" => Named(["listener", "viz", "mute"]),
            "set_default_window_size" => Named(["hd", "2k", "4k", "1920x1080", "2560x1440", "3840x2160"]),
            "frame_cap" => Named(["unlimited", "30", "60", "120", "144", "0"]),
            "reset" => Named(["game", "debug", "profiler", "all"]),
            _ => ToggleCommand(name) ? Named(Toggles) : []
        };
    }

    private static bool ToggleCommand(string name) {
        return name is "fog" or "unlock_campaigns" or "unlock_speedrun"
            or "mp_intro" or "hide_status" or "show_keys"
            or "tile_grid" or "collision_box" or "debug_hud" or "t1_profiler" or "hp_debug"
            or "show_outer_edge" or "hear_enemy"
            or "god" or "ai" or "give_fund"
            or "freeze_the_game"
            or "turn_off_ai" or "turn_off_path_finding"
            or "turn_off_collision" or "turn_off_spatial_queries"
            or "turn_off_combat" or "turn_off_movement"
            or "max_unit_limit_10k";
    }

    private static List<CompleteItem> AutoSkirmish(DebugRuntimeState runtime) {
        var items = new List<CompleteItem>();
        items.AddRange(Named(Toggles));
        items.AddRange(Named(CycleTokens));
        for (var i = 0; i <= 8; i++) {
            items.Add(new CompleteItem(i.ToString()));
        }

        foreach (var (id, title) in DebugAssetIndex.FromRuntime(runtime).Maps) {
            items.Add(new CompleteItem(id, title));
        }

        return items;
    }

    private static List<CompleteItem> SpawnDefs(DebugRuntimeState runtime) {
        var assets = DebugAssetIndex.FromRuntime(runtime);
        var items = new List<CompleteItem>(assets.Units.Count + assets.Buildings.Count);
        foreach (var id in assets.Units) {
            items.Add(new CompleteItem(id));
        }

        foreach (var id in assets.Buildings) {
            items.Add(new CompleteItem(id));
        }

        return items;
    }

    private static bool LooksLikeAssetQuery(string query) {
        if (query.Length < 2) {
            return false;
        }

        foreach (var ch in query) {
            if (!char.IsDigit(ch)) {
                return true;
            }
        }

        return false;
    }

    private static List<CompleteItem> AllAssets(DebugRuntimeState runtime) {
        var assets = DebugAssetIndex.FromRuntime(runtime);
        var items = new List<CompleteItem>();
        foreach (var (id, title) in assets.Maps) {
            items.Add(new CompleteItem(id, title));
        }

        foreach (var id in assets.Missions) {
            items.Add(new CompleteItem(id));
        }

        foreach (var id in assets.Units) {
            items.Add(new CompleteItem(id));
        }

        foreach (var id in assets.Buildings) {
            items.Add(new CompleteItem(id));
        }

        foreach (var id in assets.Weapons) {
            items.Add(new CompleteItem(id));
        }

        return items;
    }

    private static List<CompleteItem> TimeOfDayArgs() {
        var items = Hours();
        items.AddRange(Named(Toggles));
        return items;
    }

    private static List<CompleteItem> Hours() {
        var items = new List<CompleteItem>(24);
        for (var h = 0; h < 24; h++) {
            items.Add(new CompleteItem(h.ToString("00")));
        }

        return items;
    }

    private static List<CompleteItem> Ranks() {
        var items = new List<CompleteItem>();
        for (var i = 0; i <= RankCatalog.MaxLevel; i++) {
            var display = RankCatalog.DisplayName(i);
            items.Add(new CompleteItem(display.Replace(' ', '_'), display, i.ToString()));
        }

        return items;
    }

    private static List<CompleteItem> Named(IReadOnlyList<string> values) {
        var items = new List<CompleteItem>(values.Count);
        foreach (var value in values) {
            items.Add(new CompleteItem(value));
        }

        return items;
    }

    private static List<string> Rank(string query, List<CompleteItem> items) {
        if (items.Count == 0) {
            return [];
        }

        if (query.Length == 0) {
            return items.Select(item => item.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(MaxHits)
                .ToList();
        }

        var hits = new List<(string Value, int Kind, int Index, int Length)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in items) {
            if (!TryBest(query, item, out var kind, out var index)) {
                continue;
            }

            if (!seen.Add(item.Value)) {
                continue;
            }

            hits.Add((item.Value, kind, index, item.Value.Length));
        }

        hits.Sort((a, b) => {
            var kind = a.Kind.CompareTo(b.Kind);
            if (kind != 0) {
                return kind;
            }

            var idx = a.Index.CompareTo(b.Index);
            if (idx != 0) {
                return idx;
            }

            var len = a.Length.CompareTo(b.Length);
            return len != 0 ? len : string.Compare(a.Value, b.Value, StringComparison.OrdinalIgnoreCase);
        });

        if (hits.Count == 0) {
            return [];
        }

        var bestKind = hits[0].Kind;
        return hits.Where(hit => hit.Kind == bestKind).Take(MaxHits).Select(hit => hit.Value).ToList();
    }

    private static bool TryBest(string query, CompleteItem item, out int kind, out int index) {
        kind = DebugCommandMatch.NoMatch;
        index = int.MaxValue;
        var any = false;
        foreach (var label in item.Labels()) {
            if (!DebugCommandMatch.TryScore(query, label, out var k, out var i)) {
                continue;
            }

            any = true;
            if (k < kind || (k == kind && i < index)) {
                kind = k;
                index = i;
            }
        }

        return any;
    }

    private readonly record struct CompleteItem(string Value, params string[] Also) {
        public IEnumerable<string> Labels() {
            yield return Value;
            foreach (var extra in Also) {
                if (!string.IsNullOrWhiteSpace(extra)) {
                    yield return extra;
                }
            }
        }
    }
}
