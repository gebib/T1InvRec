namespace T1InvRec.Data.Layout;

/// <summary>
///     Display sizes for Settings. HUD, menus, and world sprites stay 1:1 design pixels —
///     a 5120×2160 window must not 2× the chrome or camera. Extra pixels show more of the map.
/// </summary>
public static class DisplayResolutions {
    public const string Hd = "1920x1080";
    public const string Qhd = "2560x1440";
    public const string Uhd = "3840x2160";

    public static readonly string[] Ids = [Hd, Qhd, Uhd];

    private static readonly (int Width, int Height, string Id)[] Presets = [
        (1920, 1080, Hd),
        (2560, 1440, Qhd),
        (3840, 2160, Uhd)
    ];

    public static string Format(int width, int height) {
        return width + "x" + height;
    }

    public static bool TryParse(string? id, out int width, out int height) {
        width = 0;
        height = 0;
        if (string.IsNullOrWhiteSpace(id)) {
            return false;
        }

        var parts = id.Split('x', 'X');
        return parts.Length == 2
            && int.TryParse(parts[0], out width)
            && int.TryParse(parts[1], out height)
            && width > 0
            && height > 0;
    }

    /// <summary>Presets that fit the monitor, plus the native max when it is not already a preset.</summary>
    public static string[] OptionsFor(int nativeWidth, int nativeHeight, string? current = null) {
        return OptionsFor(nativeWidth, nativeHeight, Array.Empty<(int, int)>(), current);
    }

    /// <summary>
    ///     Presets and extra modes that fit <paramref name="nativeWidth"/>×<paramref name="nativeHeight"/>.
    ///     Extra sizes larger than this monitor are ignored (another panel’s 4K must not appear on 1080p).
    /// </summary>
    public static string[] OptionsFor(
        int nativeWidth,
        int nativeHeight,
        IEnumerable<(int Width, int Height)> extras,
        string? current = null) {
        var extraList = extras?.ToList() ?? [];
        var list = new List<string>();
        foreach (var preset in Presets) {
            if (Fits(preset.Width, preset.Height, nativeWidth, nativeHeight)) {
                list.Add(preset.Id);
            }
        }

        AddIfFits(list, nativeWidth, nativeHeight, nativeWidth, nativeHeight);
        foreach (var extra in extraList) {
            AddIfFits(list, extra.Width, extra.Height, nativeWidth, nativeHeight);
        }

        if (TryParse(current, out var curW, out var curH)) {
            AddIfFits(list, curW, curH, nativeWidth, nativeHeight);
        }

        if (list.Count == 0) {
            list.Add(Hd);
        }

        return list
            .OrderBy(id => TryParse(id, out var w, out var h) ? (long)w * h : 0)
            .ToArray();
    }

    /// <summary>The monitor’s own max when it meets the 1920×1080 floor; otherwise the largest preset that fits.</summary>
    public static string Recommend(int nativeWidth, int nativeHeight) {
        if (Fits(nativeWidth, nativeHeight, nativeWidth, nativeHeight)
            && nativeWidth >= LetterboxMath.DesignWidth
            && nativeHeight >= LetterboxMath.DesignHeight) {
            return Format(nativeWidth, nativeHeight);
        }

        var best = Hd;
        foreach (var preset in Presets) {
            if (Fits(preset.Width, preset.Height, nativeWidth, nativeHeight)) {
                best = preset.Id;
            }
        }

        return best;
    }

    /// <summary>Keep a saved id only when it still fits this monitor; otherwise the native recommend.</summary>
    public static string ClampToNative(string? current, int nativeWidth, int nativeHeight) {
        if (TryParse(current, out var width, out var height)
            && Fits(width, height, nativeWidth, nativeHeight)) {
            return Format(width, height);
        }

        return Recommend(nativeWidth, nativeHeight);
    }

    /// <summary>
    ///     HUD / world never grow with Settings resolution. Scale-down only if the back buffer
    ///     is somehow below 1920×1080 (the window minimum should prevent that).
    /// </summary>
    public static float UiScaleClamped(string resolution, int bufferWidth, int bufferHeight) {
        var width = bufferWidth;
        var height = bufferHeight;
        if (width <= 0 || height <= 0) {
            if (!TryParse(resolution, out width, out height)) {
                return 1f;
            }
        }

        return UiScale(width, height);
    }

    /// <summary>Always 1 at or above 1920×1080. Never upscale HUD or the isometric camera.</summary>
    public static float UiScale(int resolutionWidth, int resolutionHeight) {
        if (resolutionWidth <= 0 || resolutionHeight <= 0) {
            return 1f;
        }

        if (resolutionWidth >= LetterboxMath.DesignWidth && resolutionHeight >= LetterboxMath.DesignHeight) {
            return 1f;
        }

        var scale = Math.Min(
            resolutionWidth / (float)LetterboxMath.DesignWidth,
            resolutionHeight / (float)LetterboxMath.DesignHeight);
        return Math.Max(0.01f, scale);
    }

    public static float UiScale(string resolution) {
        return TryParse(resolution, out var width, out var height) ? UiScale(width, height) : 1f;
    }

    public static bool Fits(int width, int height, int nativeWidth, int nativeHeight) {
        return width >= LetterboxMath.DesignWidth
            && height >= LetterboxMath.DesignHeight
            && width <= nativeWidth
            && height <= nativeHeight;
    }

    private static void AddIfFits(List<string> list, int width, int height, int nativeWidth, int nativeHeight) {
        if (!Fits(width, height, nativeWidth, nativeHeight)) {
            return;
        }

        var id = Format(width, height);
        if (!list.Contains(id, StringComparer.OrdinalIgnoreCase)) {
            list.Add(id);
        }
    }
}
