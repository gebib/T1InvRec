namespace T1InvRec.Data.Layout;

/// <summary>
///     Uniform scale of the 1920×1080 design canvas into a window, with letterbox offsets.
///     Click hit-testing must use the same mapping as drawing.
/// </summary>
public readonly record struct LetterboxFit(
    float Scale,
    int OffsetX,
    int OffsetY,
    int ViewWidth,
    int ViewHeight,
    int DesignWidth,
    int DesignHeight) {
    public (int X, int Y) ScreenToDesign(int screenX, int screenY) {
        if (Scale <= 0f) {
            return (0, 0);
        }

        return (
            (int)((screenX - OffsetX) / Scale),
            (int)((screenY - OffsetY) / Scale));
    }

    public (int X, int Y) DesignToScreen(int designX, int designY) {
        return (
            OffsetX + (int)Math.Round(designX * Scale),
            OffsetY + (int)Math.Round(designY * Scale));
    }

    /// <summary>
    ///     Client area in design units. Wider/taller windows extend past 0..1920×1080 into the letterbox.
    /// </summary>
    public (int X, int Y, int Width, int Height) DesignWorkArea() {
        if (Scale <= 0f) {
            return (0, 0, DesignWidth, DesignHeight);
        }

        return (
            (int)Math.Floor(-OffsetX / (double)Scale),
            (int)Math.Floor(-OffsetY / (double)Scale),
            (int)Math.Ceiling(ViewWidth / (double)Scale),
            (int)Math.Ceiling(ViewHeight / (double)Scale));
    }
}

/// <summary>
///     Shared letterbox math for menus, pause, loading, and the debug terminal.
///     The 1920×1080 frame never upscales: extra window space is empty margin around a centered canvas.
///     Scale-down is only a fallback if the window is somehow below the 1920×1080 minimum.
/// </summary>
public static class LetterboxMath {
    public const int DesignWidth = 1920;
    public const int DesignHeight = 1080;

    public static LetterboxFit Fit(int viewWidth, int viewHeight, int designWidth = DesignWidth, int designHeight = DesignHeight) {
        viewWidth = Math.Max(1, viewWidth);
        viewHeight = Math.Max(1, viewHeight);
        designWidth = Math.Max(1, designWidth);
        designHeight = Math.Max(1, designHeight);

        var scale = Math.Min(viewWidth / (float)designWidth, viewHeight / (float)designHeight);
        if (scale > 1f) {
            scale = 1f;
        }

        var scaledW = (int)Math.Round(designWidth * scale);
        var scaledH = (int)Math.Round(designHeight * scale);
        return new LetterboxFit(
            scale,
            (viewWidth - scaledW) / 2,
            (viewHeight - scaledH) / 2,
            viewWidth,
            viewHeight,
            designWidth,
            designHeight);
    }

    /// <summary>
    ///     Place a texture at 1:1 pixels, centered. Never scale. Odd remainders become extra black on the +X/+Y side.
    /// </summary>
    public static (int X, int Y, int Width, int Height) NativeCentered(int viewWidth, int viewHeight, int textureWidth, int textureHeight) {
        return (
            (viewWidth - textureWidth) / 2,
            (viewHeight - textureHeight) / 2,
            textureWidth,
            textureHeight);
    }
}
