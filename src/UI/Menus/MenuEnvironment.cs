using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Layout;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Full-window menu environment. Today: a still, native pixels, centered, never scaled.
///     Later: a non-interactive 3D scene that fills the viewport. The 1920×1080 menu plate sits in front.
/// </summary>
public static class MenuEnvironment {
    public static void DrawStill(SpriteBatch spriteBatch, Texture2D still, int viewWidth, int viewHeight) {
        var (x, y, w, h) = LetterboxMath.NativeCentered(viewWidth, viewHeight, still.Width, still.Height);
        spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
        spriteBatch.Draw(still, new Rectangle(x, y, w, h), Color.White);
        spriteBatch.End();
    }
}
