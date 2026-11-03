namespace T1InvRec.Data.Debug;

/// <summary>
    ///     Integer debug speed: 1 is normal, above 1 is faster, below 1 is slower.
///     Allowed range is -10 … +20.
/// </summary>
public static class DebugTimeScale {
    public const int Min = -10;
    public const int Max = 20;
    public const int Default = 1;

    public static bool TryParse(string? token, out int setting) {
        setting = Default;
        if (string.IsNullOrWhiteSpace(token) || !int.TryParse(token.Trim(), out var parsed)) {
            return false;
        }

        if (parsed < Min || parsed > Max) {
            return false;
        }

        setting = parsed;
        return true;
    }

    /// <summary>1 → 1×, 2 → 2×, 0 → ½×, -1 → ⅓×, -10 → 1/12×, 20 → 20×.</summary>
    public static float Multiplier(int setting) {
        var n = Math.Clamp(setting, Min, Max);
        return n >= 1 ? n : 1f / (2 - n);
    }

    public static string Format(int setting) {
        return setting + " (" + Multiplier(setting).ToString("0.###") + "x)";
    }
}
