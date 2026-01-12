using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Single 1×1 white texel stretched and tinted through SpriteBatch.
///     Solid panels, dimmers, and hairline borders must use this — never a pre-rendered PNG —
///     so edges stay razor-sharp at every window size.
/// </summary>
public static class UiPixel {
    public static Texture2D Create(GraphicsDevice device) {
        var pixel = new Texture2D(device, 1, 1, false, SurfaceFormat.Color);
        pixel.SetData([Color.White]);
        return pixel;
    }

    public static void Fill(SpriteBatch spriteBatch, Texture2D pixel, Rectangle bounds, Color color) {
        spriteBatch.Draw(pixel, UiSnap.Rect(bounds), color);
    }

    public static void LineH(SpriteBatch spriteBatch, Texture2D pixel, int x, int y, int width, Color color, int thickness = 1) {
        Fill(spriteBatch, pixel, new Rectangle(x, y, width, thickness), color);
    }

    public static void LineV(SpriteBatch spriteBatch, Texture2D pixel, int x, int y, int height, Color color, int thickness = 1) {
        Fill(spriteBatch, pixel, new Rectangle(x, y, thickness, height), color);
    }

    public static void Border(SpriteBatch spriteBatch, Texture2D pixel, Rectangle bounds, Color color, int thickness = 1) {
        var r = UiSnap.Rect(bounds);
        var t = Math.Max(1, thickness);
        LineH(spriteBatch, pixel, r.X, r.Y, r.Width, color, t);
        LineH(spriteBatch, pixel, r.X, r.Bottom - t, r.Width, color, t);
        LineV(spriteBatch, pixel, r.X, r.Y, r.Height, color, t);
        LineV(spriteBatch, pixel, r.Right - t, r.Y, r.Height, color, t);
    }
}
