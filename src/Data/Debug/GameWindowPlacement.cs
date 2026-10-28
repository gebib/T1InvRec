using T1InvRec.Data.Layout;

namespace T1InvRec.Data.Debug;

/*
 * File: src/Data/Debug/GameWindowPlacement.cs
 *
 * OS game-window box for set_default_window_size. Not the debug-terminal term_size.
 * Clamp keeps at least a sliver of the title bar on the desktop so a saved
 * position from another monitor does not hide the window.
 */

/// <summary>Saved game-window position and client size.</summary>
public readonly struct GameWindowPlacement {
    public const int EdgeSlop = 80;

    public GameWindowPlacement(int x, int y, int width, int height, bool maximized = false) {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Maximized = maximized;
    }

    public int X { get; }
    public int Y { get; }
    public int Width { get; }
    public int Height { get; }
    public bool Maximized { get; }

    public bool HasSize =>
        Width >= LetterboxMath.DesignWidth && Height >= LetterboxMath.DesignHeight;

    /// <summary>
    ///     True when <c>set_default_window_size</c> (or a saved box) is not the implicit 1920×1080 default.
    ///     The default must not override Settings resolution / recommended size.
    /// </summary>
    public bool IsCustomSize =>
        HasSize
        && (Width != LetterboxMath.DesignWidth
            || Height != LetterboxMath.DesignHeight
            || Maximized);

    public GameWindowPlacement ClampToDesktop(int desktopWidth, int desktopHeight) {
        var w = Math.Max(Width, LetterboxMath.DesignWidth);
        var h = Math.Max(Height, LetterboxMath.DesignHeight);
        var deskW = Math.Max(1, desktopWidth);
        var deskH = Math.Max(1, desktopHeight);
        var minX = EdgeSlop - w;
        var minY = EdgeSlop - h;
        var maxX = deskW - EdgeSlop;
        var maxY = deskH - EdgeSlop;
        if (maxX < minX) {
            maxX = minX;
        }

        if (maxY < minY) {
            maxY = minY;
        }

        return new GameWindowPlacement(
            Math.Clamp(X, minX, maxX),
            Math.Clamp(Y, minY, maxY),
            w,
            h,
            Maximized);
    }

    public string Describe() {
        var box = $"{Width}x{Height} @ {X},{Y}";
        return Maximized ? box + " maximized" : box;
    }
}
