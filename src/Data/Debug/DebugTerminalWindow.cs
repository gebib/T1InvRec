using T1InvRec.Data.Layout;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Framed debug-terminal window in design units. Origin can leave the 1920×1080 plate
///     when the real client is larger (letterbox / pillarbox).
/// </summary>
public static class DebugTerminalWindow {
    public const float WidthOfPanel = 0.9f;
    public const int PlateMargin = 16;
    public const int CaptionHeight = 32;
    /// <summary>Equal pad above and below the command line inside the bottom well.</summary>
    public const int InputWellPad = 4;
    public const int CloseSize = 32;
    public const int MinWidth = 400;
    public const int MinHeight = 280;
    public const int MaxWidth = 8192;
    public const int MaxHeight = 8192;

    public static int DefaultWidth => (int)Math.Round(LetterboxMath.DesignWidth * WidthOfPanel);
    public static int DefaultHeight => LetterboxMath.DesignHeight - PlateMargin * 2;
    public static string DefaultSizeToken => DefaultWidth + "x" + DefaultHeight;
    public static string DefaultSizeUsage => "<" + DefaultSizeToken + ">";

    public static (int X, int Y, int Width, int Height) DefaultBounds() {
        var width = DefaultWidth;
        var height = DefaultHeight;
        var x = (LetterboxMath.DesignWidth - width) / 2;
        var y = PlateMargin;
        return (x, y, width, height);
    }

    public static bool TryParseSize(string? text, out int width, out int height) {
        width = DefaultWidth;
        height = DefaultHeight;
        if (string.IsNullOrWhiteSpace(text)) {
            return false;
        }

        var parts = text.Trim().Split(['x', 'X', '*', '×'], 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2
            || !int.TryParse(parts[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var w)
            || !int.TryParse(parts[1], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var h)) {
            return false;
        }

        width = Math.Clamp(w, MinWidth, MaxWidth);
        height = Math.Clamp(h, MinHeight, MaxHeight);
        return true;
    }

    public static (int X, int Y) CenterOrigin(int width, int height) {
        return (
            (LetterboxMath.DesignWidth - width) / 2,
            (LetterboxMath.DesignHeight - height) / 2);
    }

    public static (int X, int Y) ClampOrigin(
        int x,
        int y,
        int width,
        int height,
        int workX,
        int workY,
        int workWidth,
        int workHeight) {
        var maxX = workX + workWidth - width;
        var maxY = workY + workHeight - height;
        x = maxX < workX ? workX : Math.Clamp(x, workX, maxX);
        y = maxY < workY ? workY : Math.Clamp(y, workY, maxY);
        return (x, y);
    }

    /// <summary>
    ///     Bottom command well. One line, or two when a progress row is showing.
    ///     Callers vertically center the typed line in this strip.
    /// </summary>
    public static int InputWellHeight(float lineHeight, bool progress) {
        var lines = progress ? 2 : 1;
        return InputWellPad * 2 + (int)MathF.Round(lineHeight * lines);
    }

    public static (int X, int Y, int Width, int Height) CaptionBounds(int panelX, int panelY, int panelWidth) {
        return (panelX, panelY, panelWidth, CaptionHeight);
    }

    public static (int X, int Y, int Width, int Height) CloseBounds(int panelX, int panelY, int panelWidth) {
        return (panelX + panelWidth - CloseSize, panelY, CloseSize, CaptionHeight);
    }

    public static (int X, int Y, int Width, int Height) DragBounds(int panelX, int panelY, int panelWidth) {
        return (panelX, panelY, Math.Max(0, panelWidth - CloseSize), CaptionHeight);
    }

    public static bool Contains(int x, int y, int width, int height, int px, int py) {
        return px >= x && py >= y && px < x + width && py < y + height;
    }
}
