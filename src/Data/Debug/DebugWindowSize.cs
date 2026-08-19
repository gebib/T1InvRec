using T1InvRec.Data.Layout;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Parses <c>set_default_window_size</c> tokens: <c>hd</c>, <c>2k</c>, or <c>WIDTHxHEIGHT</c>.
///     Below the 1920×1080 design minimum is rejected (the OS window cannot shrink past that).
/// </summary>
public static class DebugWindowSize {
    public const string Command = "set_default_window_size";
    public const string Usage = "set_default_window_size [size]";
    public const string UsageHint = "set_default_window_size [hd | 2k | widthxheight]";

    public static bool TryParse(IReadOnlyList<string> args, out int width, out int height) {
        width = 0;
        height = 0;
        if (args is null || args.Count == 0) {
            return false;
        }

        if (args.Count >= 2
            && int.TryParse(args[0], out var splitW)
            && int.TryParse(args[1], out var splitH)) {
            return Accept(splitW, splitH, out width, out height);
        }

        return TryParseToken(args[0], out width, out height);
    }

    public static bool TryParseToken(string? raw, out int width, out int height) {
        width = 0;
        height = 0;
        if (string.IsNullOrWhiteSpace(raw)) {
            return false;
        }

        var token = raw.Trim().ToLowerInvariant();
        if (token is "hd" or "1080" or "1080p") {
            return Accept(LetterboxMath.DesignWidth, LetterboxMath.DesignHeight, out width, out height);
        }

        if (token is "2k" or "qhd" or "1440" or "1440p") {
            return Accept(2560, 1440, out width, out height);
        }

        if (token is "4k" or "uhd" or "2160" or "2160p") {
            return Accept(3840, 2160, out width, out height);
        }

        token = token.Replace('×', 'x').Replace('*', 'x');
        var parts = token.Split('x');
        if (parts.Length != 2
            || !int.TryParse(parts[0], out var w)
            || !int.TryParse(parts[1], out var h)) {
            return false;
        }

        return Accept(w, h, out width, out height);
    }

    public static string Label(int width, int height) {
        if (width == LetterboxMath.DesignWidth && height == LetterboxMath.DesignHeight) {
            return "1920x1080 (hd)";
        }

        if (width == 2560 && height == 1440) {
            return "2560x1440 (2k)";
        }

        if (width == 3840 && height == 2160) {
            return "3840x2160 (4k)";
        }

        return width + "x" + height;
    }

    public static GameWindowPlacement Centered(int width, int height, int desktopWidth, int desktopHeight) {
        var w = Math.Max(width, LetterboxMath.DesignWidth);
        var h = Math.Max(height, LetterboxMath.DesignHeight);
        var x = (desktopWidth - w) / 2;
        var y = (desktopHeight - h) / 2;
        return new GameWindowPlacement(x, y, w, h);
    }

    private static bool Accept(int w, int h, out int width, out int height) {
        if (w < LetterboxMath.DesignWidth || h < LetterboxMath.DesignHeight) {
            width = 0;
            height = 0;
            return false;
        }

        width = w;
        height = h;
        return true;
    }
}
