using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.HUD;

/// <summary>
///     Bottom-left of the world pane (left of the RA2 sidebar), in viewport pixels.
///     Grows with HUD <c>uiScale</c> and follows window resize.
///     Width is a slice of the world pane, never wider than an A4 type column.
///     Log height is a slice of the host pane (window, or the on-screen blue map rect).
/// </summary>
public static class ChatHudPlace {
    public const int MinWidthDesign = 360;
    public const int TabHeightDesign = 26;
    /// <summary>Live ALL overlay (chat closed). RTS combat-log convention: about one fifth of the view.</summary>
    public const float IdleHeightOfView = 0.22f;
    /// <summary>Open scrollback. A bit under one third — room to scroll without covering the map.</summary>
    public const float OpenHeightOfView = 0.28f;
    public const int MinLogLines = 4;
    public const int MaxLogLines = 24;

    /// <summary>
    ///     A4 type area: 210mm page minus ~25mm margins each side = 160mm.
    ///     160mm at 96 CSS dpi is 160 / 25.4 × 96 ≈ 605px. Longest readable column at uiScale 1.
    ///     1080p 32% of the world pane is already under this; 5K 32% is not.
    /// </summary>
    public const int A4TypeAreaPx = 605;

    /// <summary>Conventional HUD inset from the pane edge (not flush). Text starts further in by <see cref="TextInsetDesign"/>.</summary>
    public const int EdgePadDesign = 24;

    /// <summary>Matches <c>UiTextField</c> PadX so log ink and the composer start on the same column.</summary>
    public const int TextInsetDesign = 10;

    public static int Px(int design, float uiScale) {
        return Math.Max(1, (int)MathF.Round(design * Math.Max(0.5f, uiScale)));
    }

    public static int WorldWidth(int viewWidth, int sidebarWidth) {
        return Math.Max(64, viewWidth - Math.Max(0, sidebarWidth));
    }

    public static Rectangle WorldPane(int viewWidth, int viewHeight, int sidebarWidth) {
        return new Rectangle(0, 0, WorldWidth(viewWidth, sidebarWidth), Math.Max(1, viewHeight));
    }

    public static int Pad(float uiScale) {
        return Px(EdgePadDesign, uiScale);
    }

    public static int TextInset(float uiScale) {
        return Px(TextInsetDesign, uiScale);
    }

    public static int MaxColumn(float uiScale) {
        return Px(A4TypeAreaPx, uiScale);
    }

    public static int Width(int viewWidth, int sidebarWidth, float uiScale) {
        return WidthInPane(WorldWidth(viewWidth, sidebarWidth), uiScale);
    }

    public static int WidthInPane(int paneWidth, float uiScale) {
        var pad = Pad(uiScale);
        var min = Px(MinWidthDesign, uiScale);
        var want = (int)MathF.Round(paneWidth * InGameChatController.WidthOfScreen);
        var room = Math.Max(1, paneWidth - pad * 2);
        var cap = Math.Min(MaxColumn(uiScale), room);
        return Math.Clamp(want, Math.Min(min, cap), cap);
    }

    /// <summary>Axis-aligned bounds of a projected map quad (blue scroll limit on screen).</summary>
    public static Rectangle ViewAabb(IReadOnlyList<Vector2> corners) {
        if (corners is null || corners.Count == 0) {
            return Rectangle.Empty;
        }

        var minX = corners[0].X;
        var minY = corners[0].Y;
        var maxX = minX;
        var maxY = minY;
        for (var i = 1; i < corners.Count; i++) {
            minX = MathF.Min(minX, corners[i].X);
            minY = MathF.Min(minY, corners[i].Y);
            maxX = MathF.Max(maxX, corners[i].X);
            maxY = MathF.Max(maxY, corners[i].Y);
        }

        var x = (int)MathF.Floor(minX);
        var y = (int)MathF.Floor(minY);
        return new Rectangle(x, y, Math.Max(1, (int)MathF.Ceiling(maxX) - x), Math.Max(1, (int)MathF.Ceiling(maxY) - y));
    }

    /// <summary>
    ///     World pane clipped to the on-screen blue scroll rectangle.
    ///     Zoomed in, blue is larger than the window so this is just the world pane.
    ///     Zoomed out, chat sits inside the visible map instead of the letterbox.
    /// </summary>
    public static Rectangle SafePane(int viewWidth, int viewHeight, int sidebarWidth, Rectangle mapView) {
        var pane = WorldPane(viewWidth, viewHeight, sidebarWidth);
        if (mapView.Width < 32 || mapView.Height < 32) {
            return pane;
        }

        var hit = Rectangle.Intersect(pane, mapView);
        return hit.Width >= 64 && hit.Height >= 64 ? hit : pane;
    }

    public static int FieldHeight(float uiScale) {
        return Px(UiTheme.TextFieldHeight, uiScale);
    }

    public static float TypeScale(float uiScale) {
        return UiType.Caption * Math.Max(0.5f, uiScale);
    }

    public static int LogLineCount(int viewHeight, float uiScale, bool open) {
        var line = Math.Max(1f, UiTypeface.LineBox(TypeScale(uiScale)));
        var frac = open ? OpenHeightOfView : IdleHeightOfView;
        var lines = (int)MathF.Floor(Math.Max(0, viewHeight) * frac / line);
        return Math.Clamp(lines, MinLogLines, MaxLogLines);
    }

    public static int LogHeight(int viewHeight, float uiScale, bool open) {
        var line = UiTypeface.LineBox(TypeScale(uiScale));
        return (int)MathF.Round(LogLineCount(viewHeight, uiScale, open) * line);
    }
}
