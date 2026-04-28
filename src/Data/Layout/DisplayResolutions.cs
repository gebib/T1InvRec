namespace T1InvRec.Data.Layout;

/// <summary>
///     Discrete display sizes and the uniform scale they apply to HUD + gameplay.
///     Window drag-resize does not change this scale; only the Settings resolution does.
/// </summary>
public static class DisplayResolutions {
    public const string Hd = "1920x1080";
    public const string Qhd = "2560x1440";
    public const string Uhd = "3840x2160";

    public static readonly string[] Ids = [Hd, Qhd, Uhd];

    private static readonly (int Width, int Height, string Id)[] Choices = [
        (1920, 1080, Hd),
        (2560, 1440, Qhd),
        (3840, 2160, Uhd)
    ];

    /// <summary>Largest shipped size that fits the player's native desktop.</summary>
    public static string Recommend(int nativeWidth, int nativeHeight) {
        var best = Hd;
        foreach (var choice in Choices) {
            if (choice.Width <= nativeWidth && choice.Height <= nativeHeight) {
                best = choice.Id;
            }
        }

        return best;
    }

    /// <summary>Uniform scale versus the 1920×1080 design (no stretch).</summary>
    public static float UiScale(int resolutionWidth, int resolutionHeight) {
        var scale = Math.Min(
            resolutionWidth / (float)LetterboxMath.DesignWidth,
            resolutionHeight / (float)LetterboxMath.DesignHeight);
        return Math.Max(1f, scale);
    }

    public static float UiScale(string resolution) {
        var parts = resolution.Split('x', 'X');
        if (parts.Length == 2
            && int.TryParse(parts[0], out var width)
            && int.TryParse(parts[1], out var height)) {
            return UiScale(width, height);
        }

        return 1f;
    }
}
