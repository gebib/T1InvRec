using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Replays;

/// <summary>
///     Display names, stamps, and superweapon icon stems for the replay browser.
/// </summary>
public static class ReplayCatalog {
    public static readonly TimeSpan AutoKeep = TimeSpan.FromDays(30);

    public static readonly (string Id, string Stem)[] Superweapons = [
        ("naaf_antimatter", "AntimatterAnnihilator"),
        ("naaf_tempest", "TempestGenerator"),
        ("acf_tsar", "TsarDevastator"),
        ("acf_swarm", "SwarmProtocol"),
        ("ufo_gravity_invertor", "GravityInverter"),
        ("ufo_event_horizon", "EventHorizonWeapon")
    ];

    public static DateTime LocalRecorded(DateTimeOffset recordedUtc) {
        return recordedUtc.ToLocalTime().DateTime;
    }

    public static string DateText(DateTimeOffset recordedUtc) {
        return LocalRecorded(recordedUtc).ToString("MM/dd/yy", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string TimeText(DateTimeOffset recordedUtc) {
        return LocalRecorded(recordedUtc).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string Stamp(DateTimeOffset recordedUtc) {
        return DateText(recordedUtc) + " " + TimeText(recordedUtc);
    }

    public static string DisplayName(ReplayRecord replay, string mapTitle = "") {
        _ = mapTitle;
        var stamp = Stamp(replay.RecordedUtc);
        var suffix = (replay.TitleSuffix ?? "").Trim();
        return suffix.Length == 0 ? stamp : stamp + " " + suffix;
    }

    public static string SuffixOf(string displayName) {
        var text = (displayName ?? "").Trim();
        if (text.StartsWith('[') && text.IndexOf(']') is var close and >= 0) {
            return close + 1 >= text.Length ? "" : text[(close + 1)..].Trim();
        }

        if (text.Length >= 14 && text[2] == '/' && text[5] == '/' && text[8] == ' ') {
            return text.Length == 14 ? "" : text[14..].Trim();
        }

        return text;
    }

    public static string ApplySuffix(ReplayRecord replay, string suffix) {
        var clean = (suffix ?? "").Replace("[", "", StringComparison.Ordinal).Replace("]", "", StringComparison.Ordinal).Trim();
        replay.TitleSuffix = clean.Length > 48 ? clean[..48] : clean;
        if (clean.Length > 0) {
            replay.Kept = true;
        }

        return replay.TitleSuffix;
    }

    public static int DeployColorIndex(ReplayRecord replay, ReplaySwEvent ev) {
        if (ev.ColorIndex is int stored && stored >= 0 && stored < SlotPalette.Count) {
            return stored;
        }

        var faction = WeaponFaction(ev.WeaponId);
        var players = replay.Players ?? [];
        var matches = new List<ReplayPlayer>();
        foreach (var player in players) {
            if (PlayerFaction(player.Faction) == faction) {
                matches.Add(player);
            }
        }

        if (matches.Count == 0) {
            return players.Count > 0
                ? Math.Clamp(players[0].ColorIndex, 0, SlotPalette.Count - 1)
                : SlotPalette.NaafIndex;
        }

        var prior = 0;
        foreach (var other in replay.SuperWeaponEvents ?? []) {
            if (ReferenceEquals(other, ev)) {
                break;
            }

            if (WeaponFaction(other.WeaponId) == faction) {
                prior++;
            }
        }

        return Math.Clamp(matches[prior % matches.Count].ColorIndex, 0, SlotPalette.Count - 1);
    }

    public static FactionId WeaponFaction(string weaponId) {
        var id = (weaponId ?? "").Trim().ToLowerInvariant();
        if (id.StartsWith("acf", StringComparison.Ordinal)) {
            return FactionId.ACF;
        }

        if (id.StartsWith("ufo", StringComparison.Ordinal)) {
            return FactionId.UFO_Kethrani;
        }

        return FactionId.NAAF;
    }

    private static FactionId PlayerFaction(string faction) {
        return Enum.TryParse(faction, true, out FactionId parsed) && parsed != FactionId.None
            ? parsed
            : FactionId.NAAF;
    }

    public const int MaxNickChars = 15;

    public static int PlayerCount(ReplayRecord replay) {
        var listed = replay.Players?.Count ?? 0;
        if (listed > 0) {
            return Math.Min(ReplayCensus.MaxPlayers, listed);
        }

        return Math.Clamp(replay.OccupiedSlots, 0, ReplayCensus.MaxPlayers);
    }

    public static int SpectatorCount(ReplayRecord replay) {
        return Math.Clamp(replay.Spectators, 0, ReplayCensus.MaxSpectators);
    }

    public static string NickLabel(string? name) {
        var text = (name ?? "").Trim();
        if (text.Length <= MaxNickChars) {
            return text;
        }

        return text[..(MaxNickChars - 1)] + "…";
    }

    public static int StartPosition(ReplayPlayer player, int index) {
        return player.Position > 0 ? player.Position : index + 1;
    }

    /// <summary>
    ///     Occupied players only, grouped by team. Unused map slots are never listed.
    ///     When <paramref name="yoursName"/> matches, that player is first, then their team, then other teams.
    /// </summary>
    public static List<int> RosterOrder(IReadOnlyList<ReplayPlayer> players, string? yoursName = null) {
        var roster = players ?? [];
        var order = new List<int>(roster.Count);
        if (roster.Count == 0) {
            return order;
        }

        var yours = -1;
        var host = (yoursName ?? "").Trim();
        if (host.Length > 0) {
            for (var i = 0; i < roster.Count; i++) {
                if (string.Equals(roster[i].Name, host, StringComparison.OrdinalIgnoreCase)) {
                    yours = i;
                    break;
                }
            }
        }

        var teams = roster
            .Select((player, index) => (player.Team, index))
            .GroupBy(row => row.Team)
            .OrderBy(group => group.Key)
            .ToList();

        if (yours >= 0) {
            var yourTeam = roster[yours].Team;
            order.Add(yours);
            for (var i = 0; i < roster.Count; i++) {
                if (i != yours && roster[i].Team == yourTeam) {
                    order.Add(i);
                }
            }

            foreach (var group in teams) {
                if (group.Key == yourTeam) {
                    continue;
                }

                foreach (var row in group) {
                    order.Add(row.index);
                }
            }

            return order;
        }

        foreach (var group in teams) {
            foreach (var row in group) {
                order.Add(row.index);
            }
        }

        return order;
    }

    /// <summary>
    ///     Occupied player indexes grouped by team. <paramref name="maxSlots"/> is the map cap and is not padded.
    /// </summary>
    public static List<int?> SeatCells(IReadOnlyList<ReplayPlayer> players, int maxSlots) {
        _ = maxSlots;
        return RosterOrder(players).Select(index => (int?)index).ToList();
    }

    public static bool Expired(ReplayRecord replay, DateTimeOffset now) {
        return !replay.Kept && now - replay.RecordedUtc > AutoKeep;
    }

    public static string MapKey(string mapId) {
        var id = (mapId ?? "").Trim().ToLowerInvariant().Replace('-', '_');
        if (id is "hilo_bay" or "sk_4v4_atoll") {
            return "sk_4v4_atoll";
        }

        return id switch {
            "sk_1v1_dunes" => "sk_1v1_dunes",
            "sk_2v2_ridge" => "sk_2v2_ridge",
            "sk_2v2_harbor" => "sk_2v2_harbor",
            "sk_3v3_delta" => "sk_3v3_delta",
            "sk_3v3_basin" => "sk_3v3_basin",
            "sk_4v4_atoll" => "sk_4v4_atoll",
            "sk_4v4_isthmus" => "sk_4v4_isthmus",
            _ => "sk_1v1_hilo"
        };
    }

    public static string MapTitle(string mapId) {
        return TryKnownMap(mapId, out var map) ? map.Title : FallbackMapName(mapId);
    }

    public static string PlaceName(string mapId) {
        return TryKnownMap(mapId, out var map) ? map.Place : FallbackMapName(mapId);
    }

    public static string VictoryKey(string victory) {
        return victory?.Trim() switch {
            "DestroyHq" => "ui.skirmish.victory.destroy_hq",
            "CaptureHq" => "ui.skirmish.victory.capture_hq",
            _ => "ui.options.victory.destroy_everything"
        };
    }

    public static string ModeKey(string mode) {
        return mode?.Trim().ToLowerInvariant() switch {
            "campaign" => "ui.replays.mode.campaign",
            "speedrun" => "ui.replays.mode.speedrun",
            "lan" => "ui.replays.mode.lan",
            "custom" => "ui.replays.mode.custom",
            "quick" => "ui.replays.mode.quick",
            _ => "ui.replays.mode.skirmish"
        };
    }

    public static string IconStem(string weaponId) {
        foreach (var (id, stem) in Superweapons) {
            if (string.Equals(id, weaponId, StringComparison.OrdinalIgnoreCase)) {
                return stem;
            }
        }

        return "";
    }

    public const int MaxBookmarks = 16;

    public static IReadOnlyList<float> BookmarkTimes(ReplayRecord replay) {
        return (replay.Bookmarks ?? [])
            .Where(t => t >= 0f)
            .OrderBy(t => t)
            .Take(MaxBookmarks)
            .ToList();
    }

    public static bool AddBookmark(ReplayRecord replay, float seconds, int lengthSeconds) {
        replay.Bookmarks ??= [];
        var t = Math.Clamp(seconds, 0f, Math.Max(0, lengthSeconds));
        foreach (var existing in replay.Bookmarks) {
            if (Math.Abs(existing - t) < 0.5f) {
                return false;
            }
        }

        if (replay.Bookmarks.Count >= MaxBookmarks) {
            return false;
        }

        replay.Bookmarks.Add(t);
        replay.Bookmarks.Sort();
        return true;
    }

    public static bool ClearBookmarks(ReplayRecord replay) {
        if (replay.Bookmarks is null || replay.Bookmarks.Count == 0) {
            return false;
        }

        replay.Bookmarks.Clear();
        return true;
    }

    public static string FormatLength(int seconds, int matchLengthSeconds = 0) {
        seconds = Math.Max(0, seconds);
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1 || matchLengthSeconds >= 3600) {
            var hours = (int)t.TotalHours;
            return hours.ToString("00", System.Globalization.CultureInfo.InvariantCulture)
                   + ":" + t.Minutes.ToString("00", System.Globalization.CultureInfo.InvariantCulture)
                   + ":" + t.Seconds.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        }

        return t.ToString(@"mm\:ss", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Timeline tick times in seconds. Matches under an hour stay evenly spaced;
    ///     longer sessions always include whole-hour marks.
    /// </summary>
    public static int[] TimelineMarks(int lengthSeconds) {
        var length = Math.Max(1, lengthSeconds);
        var marks = new SortedSet<int> { 0, length };
        if (length < 3600) {
            for (var i = 1; i < 8; i++) {
                marks.Add((int)MathF.Round(length * (i / 8f)));
            }

            return marks.ToArray();
        }

        var step = length <= 4 * 3600 ? 1800 : 3600;
        for (var t = step; t < length; t += step) {
            marks.Add(t);
        }

        for (var hour = 3600; hour < length; hour += 3600) {
            marks.Add(hour);
        }

        return marks.ToArray();
    }

    public static bool IsHourMark(int seconds) {
        return seconds > 0 && seconds % 3600 == 0;
    }

    /// <summary>
    ///     Which timeline labels fit without overlapping. Start and end win, then hour marks, then the rest.
    /// </summary>
    public static bool[] TimelineLabelMask(
        IReadOnlyList<int> marks,
        int lengthSeconds,
        int graphWidth,
        IReadOnlyList<int> labelWidths,
        int gap = 10) {
        var n = marks.Count;
        var shown = new bool[n];
        if (n == 0 || graphWidth <= 0) {
            return shown;
        }

        var length = Math.Max(1, lengthSeconds);
        var placed = new List<(int Left, int Right)>(n);
        var order = Enumerable.Range(0, n)
            .OrderBy(i => TimelineLabelRank(marks[i], length))
            .ThenBy(i => marks[i])
            .ToArray();

        foreach (var i in order) {
            var box = TimelineLabelBox(marks[i], length, graphWidth, labelWidths[i]);
            var clear = true;
            foreach (var other in placed) {
                if (box.Left < other.Right + gap && box.Right + gap > other.Left) {
                    clear = false;
                    break;
                }
            }

            if (!clear) {
                continue;
            }

            placed.Add(box);
            shown[i] = true;
        }

        return shown;
    }

    public static (int Left, int Right) TimelineLabelBox(int seconds, int lengthSeconds, int graphWidth, int labelWidth) {
        var length = Math.Max(1, lengthSeconds);
        var px = (int)MathF.Round(graphWidth * (seconds / (float)length));
        var w = Math.Max(1, labelWidth);
        int left;
        if (seconds <= 0) {
            left = 0;
        } else if (seconds >= length) {
            left = graphWidth - w;
        } else {
            left = px - w / 2;
        }

        left = Math.Clamp(left, 0, Math.Max(0, graphWidth - w));
        return (left, left + w);
    }

    private static int TimelineLabelRank(int seconds, int length) {
        if (seconds <= 0 || seconds >= length) {
            return 0;
        }

        return IsHourMark(seconds) ? 1 : 2;
    }

    private static bool TryKnownMap(string mapId, out SkirmishMapInfo map) {
        var key = NormalizeId(mapId);
        if (key is "hilo_bay") {
            key = "sk_4v4_atoll";
        }

        foreach (var row in SkirmishMapCatalog.All()) {
            if (NormalizeId(row.Id) == key) {
                map = row;
                return true;
            }
        }

        map = null!;
        return false;
    }

    private static string FallbackMapName(string mapId) {
        var name = (mapId ?? "").Trim();
        return name.Length == 0 ? "Hilo Bay" : name;
    }

    private static string NormalizeId(string mapId) {
        return (mapId ?? "").Trim().ToLowerInvariant().Replace('-', '_');
    }
}
