namespace T1InvRec.Data.Menus;

/// <summary>
///     Rank badge stems under <c>content/T1InvRec/UI/Ranks</c>. Level 11 has three interchangeable art variants.
/// </summary>
public static class RankCatalog {
    public const int MaxLevel = 11;

    public static readonly string[] LevelStems = [
        "a0_conscript",
        "a1_cadet",
        "a2_pioneer",
        "a3_vanguard_infantry",
        "a4_staff_sergeant",
        "a5_warrant_officer",
        "a6_strike_captain",
        "a7_sector_major",
        "a8_colonel_of_the_line",
        "a9_theater_commander",
        "a10_high_general"
    ];

    public static readonly string[] GrandDirectorStems = [
        "a11_grand_director_a",
        "a11_grand_director_b",
        "a11_grand_director_c"
    ];

    public static readonly string[] DisplayNames = [
        "Conscript",
        "Cadet",
        "Pioneer",
        "Vanguard Infantry",
        "Staff Sergeant",
        "Warrant Officer",
        "Strike Captain",
        "Sector Major",
        "Colonel of the Line",
        "Theater Commander",
        "High General",
        "Grand Director"
    ];

    public static int ClampLevel(int level) {
        return Math.Clamp(level, 0, MaxLevel);
    }

    public static string Stem(int level, string variant = "a") {
        level = ClampLevel(level);
        if (level < 11) {
            return LevelStems[level];
        }

        var key = (variant ?? "a").Trim().ToLowerInvariant();
        return key switch {
            "b" => GrandDirectorStems[1],
            "c" => GrandDirectorStems[2],
            _ => GrandDirectorStems[0]
        };
    }

    public static string DisplayName(int level) {
        return DisplayNames[ClampLevel(level)];
    }

    public static bool TryParse(string text, out int level, out string variant) {
        variant = "a";
        level = 0;
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var raw = text.Trim();
        if (int.TryParse(raw, out var numeric)) {
            level = ClampLevel(numeric);
            return true;
        }

        raw = raw.Replace(' ', '_').ToLowerInvariant();
        if (raw.StartsWith("a11") || raw.Contains("grand_director") || raw.Contains("granddirector")) {
            level = 11;
            if (raw.EndsWith("_b") || raw.EndsWith("-b") || raw == "b") {
                variant = "b";
            } else if (raw.EndsWith("_c") || raw.EndsWith("-c") || raw == "c") {
                variant = "c";
            }

            return true;
        }

        for (var i = 0; i < LevelStems.Length; i++) {
            if (LevelStems[i].Contains(raw, StringComparison.OrdinalIgnoreCase)
                || DisplayNames[i].Replace(" ", "_", StringComparison.Ordinal).Equals(raw, StringComparison.OrdinalIgnoreCase)
                || DisplayNames[i].Equals(text.Trim(), StringComparison.OrdinalIgnoreCase)) {
                level = i;
                return true;
            }
        }

        return false;
    }
}
