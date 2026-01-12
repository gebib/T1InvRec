using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Snaps UI geometry to integer pixels immediately before a GPU submit.
///     Sub-pixel SpriteBatch positions are the usual cause of muddy text and bleeding edges
///     when the window is not 1:1 with the 1920×1080 design space.
/// </summary>
public static class UiSnap {
    public static float Coord(float value) {
        return MathF.Round(value);
    }

    public static Vector2 Point(Vector2 value) {
        return new Vector2(MathF.Round(value.X), MathF.Round(value.Y));
    }

    public static Point Point(Point value) {
        return new Point((int)MathF.Round(value.X), (int)MathF.Round(value.Y));
    }

    public static Rectangle Rect(Rectangle value) {
        var x = (int)MathF.Round(value.X);
        var y = (int)MathF.Round(value.Y);
        var w = (int)MathF.Round(value.Width);
        var h = (int)MathF.Round(value.Height);
        return new Rectangle(x, y, Math.Max(0, w), Math.Max(0, h));
    }
}
