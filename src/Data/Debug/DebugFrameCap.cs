namespace T1InvRec.Data.Debug;

/// <summary>Studio-only FPS cap. Players use V-Sync; 0 means uncapped.</summary>
public static class DebugFrameCap {
    public const string Command = "frame_cap";
    public const string Usage = "frame_cap [fps]";
    public static readonly int[] Allowed = [0, 30, 60, 120, 144];

    public static int Clamp(int fps) {
        return Array.IndexOf(Allowed, fps) >= 0 ? fps : 0;
    }

    public static bool TryParse(string? token, out int fps) {
        fps = 0;
        if (string.IsNullOrWhiteSpace(token)) {
            return false;
        }

        var text = token.Trim();
        if (text.Equals("unlimited", StringComparison.OrdinalIgnoreCase)
            || text.Equals("off", StringComparison.OrdinalIgnoreCase)
            || text.Equals("none", StringComparison.OrdinalIgnoreCase)) {
            fps = 0;
            return true;
        }

        if (!int.TryParse(text, out var parsed) || Array.IndexOf(Allowed, parsed) < 0) {
            return false;
        }

        fps = parsed;
        return true;
    }

    public static string Format(int fps) {
        var n = Clamp(fps);
        return n <= 0 ? "unlimited" : n + " fps";
    }
}
