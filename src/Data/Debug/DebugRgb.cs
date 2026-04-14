using System.Globalization;

namespace T1InvRec.Data.Debug;

/// <summary>
///     RGB slot for debug-terminal chrome. Parsed from <c>#rrggbb</c> or three 0–255 numbers.
/// </summary>
public readonly record struct DebugRgb(byte R, byte G, byte B) {
    public string ToHex() {
        return $"#{R:X2}{G:X2}{B:X2}";
    }

    public static bool TryParse(string? text, out DebugRgb rgb) {
        rgb = default;
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var hex = text.Trim();
        if (hex.StartsWith('#')) {
            hex = hex[1..];
        }

        if (hex.Length == 3) {
            hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
        }

        if (hex.Length != 6
            || !byte.TryParse(hex.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r)
            || !byte.TryParse(hex.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g)
            || !byte.TryParse(hex.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b)) {
            return false;
        }

        rgb = new DebugRgb(r, g, b);
        return true;
    }

    public static bool TryParseArgs(IReadOnlyList<string> args, out DebugRgb rgb) {
        rgb = default;
        if (args.Count >= 3
            && byte.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var r)
            && byte.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var g)
            && byte.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var b)) {
            rgb = new DebugRgb(r, g, b);
            return true;
        }

        return args.Count >= 1 && TryParse(args[0], out rgb);
    }
}
