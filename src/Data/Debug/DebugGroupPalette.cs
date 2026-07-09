namespace T1InvRec.Data.Debug;

public readonly record struct DebugGroupStyle(DebugRgb Ink, DebugRgb Fill, byte FillAlpha);

/// <summary>
///     Help-category row colors. Fill is a dim wash; titles keep the bright ink.
/// </summary>
public static class DebugGroupPalette {
    public const byte HighlightAlpha = 16;
    public const byte DebugHighlightAlpha = 20;
    public static readonly DebugRgb DebugInk = new(255, 96, 88);
    public static readonly DebugRgb FallbackInk = new(176, 214, 168);

    private static readonly Dictionary<string, DebugRgb> Named = new(StringComparer.OrdinalIgnoreCase) {
        ["DEBUG"] = DebugInk,
        ["DEVELOPER"] = DebugInk,
        ["PLAYER"] = new(120, 232, 168),
        ["Core"] = new(186, 224, 255),
        ["Terminal"] = new(255, 198, 104),
        ["Menu"] = new(224, 186, 255),
        ["Time"] = new(148, 224, 255),
        ["God"] = new(255, 224, 128),
        ["Fog"] = new(128, 236, 208),
        ["Outcome"] = new(255, 186, 118),
        ["AI"] = new(176, 240, 148),
        ["Net"] = new(148, 186, 255),
        ["Save"] = new(244, 216, 156),
        ["Render"] = new(255, 168, 214),
        ["Audio"] = new(128, 236, 236)
    };

    public static DebugGroupStyle Style(string? line) {
        if (!TryParseHelpGroup(line, out var group)) {
            return new DebugGroupStyle(FallbackInk, Wash(FallbackInk), HighlightAlpha);
        }

        var ink = InkFor(group);
        var alpha = IsDebug(group) ? DebugHighlightAlpha : HighlightAlpha;
        return new DebugGroupStyle(ink, Wash(ink), alpha);
    }

    public static bool TryParseHelpGroup(string? text, out string group) {
        group = "";
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var token = text.Trim();
        if (token.Length < 3 || token[0] != '[' || token[^1] != ']') {
            return false;
        }

        group = token[1..^1].Trim();
        return group.Length > 0;
    }

    public static bool IsDebug(string group) {
        return group.Equals("DEBUG", StringComparison.OrdinalIgnoreCase)
            || group.Equals("DEVELOPER", StringComparison.OrdinalIgnoreCase);
    }

    public static DebugRgb InkFor(string group) {
        if (Named.TryGetValue(group, out var ink)) {
            return ink;
        }

        return HashInk(group);
    }

    /// <summary>Dark tint of the category ink so the bar does not compete with the title.</summary>
    public static DebugRgb Wash(DebugRgb ink) {
        return new DebugRgb(
            (byte)Math.Clamp((int)Math.Round(ink.R * 0.22), 0, 255),
            (byte)Math.Clamp((int)Math.Round(ink.G * 0.22), 0, 255),
            (byte)Math.Clamp((int)Math.Round(ink.B * 0.22), 0, 255));
    }

    private static DebugRgb HashInk(string group) {
        var hash = 2166136261;
        foreach (var c in group.ToUpperInvariant()) {
            hash ^= c;
            hash *= 16777619;
        }

        var hue = hash % 360u;
        return FromHsv(hue, 0.42f, 0.96f);
    }

    private static DebugRgb FromHsv(uint hue, float s, float v) {
        var c = v * s;
        var x = c * (1f - Math.Abs(hue / 60f % 2f - 1f));
        var m = v - c;
        var (r, g, b) = hue switch {
            < 60 => (c, x, 0f),
            < 120 => (x, c, 0f),
            < 180 => (0f, c, x),
            < 240 => (0f, x, c),
            < 300 => (x, 0f, c),
            _ => (c, 0f, x)
        };
        return new DebugRgb(
            (byte)Math.Clamp((int)Math.Round((r + m) * 255f), 0, 255),
            (byte)Math.Clamp((int)Math.Round((g + m) * 255f), 0, 255),
            (byte)Math.Clamp((int)Math.Round((b + m) * 255f), 0, 255));
    }
}
