using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Layout;

namespace T1InvRec.UI.Core;

/// <summary>
///     Shared draw/input state for all player-facing UI screens and widgets.
///     Layout coordinates use a 1920×1080 design space that stays 1:1 pixels when the window is larger
///     and is centered in the client area. <see cref="Scale" /> is 1 except as a fallback below the minimum.
/// </summary>
public sealed class UiContext {
    public const int DesignWidth = LetterboxMath.DesignWidth;
    public const int DesignHeight = LetterboxMath.DesignHeight;

    public UiContext(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch, SpriteFont font, Texture2D pixel) {
        GraphicsDevice = graphicsDevice;
        SpriteBatch = spriteBatch;
        Font = font;
        Pixel = pixel;
    }

    public GraphicsDevice GraphicsDevice { get; }
    public SpriteBatch SpriteBatch { get; }
    public SpriteFont Font { get; }
    public Texture2D Pixel { get; }

    public float Scale { get; private set; } = 1f;
    public Point DesignOffset { get; private set; }

    public void BeginFrame(SamplerState? sampler = null) {
        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        Scale = fit.Scale;
        DesignOffset = new Point(fit.OffsetX, fit.OffsetY);

        SpriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            sampler ?? SamplerState.PointClamp,
            transformMatrix: Matrix.CreateTranslation(DesignOffset.X, DesignOffset.Y, 0)
                             * Matrix.CreateScale(Scale, Scale, 1f));
    }

    public void EndFrame() {
        SpriteBatch.End();
    }

    public Rectangle ToDesign(Rectangle screenBounds) {
        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var (x, y) = fit.ScreenToDesign(screenBounds.X, screenBounds.Y);
        var (x2, y2) = fit.ScreenToDesign(screenBounds.Right, screenBounds.Bottom);
        return new Rectangle(x, y, Math.Max(0, x2 - x), Math.Max(0, y2 - y));
    }

    public UiInputSnapshot CaptureInput() {
        var viewport = GraphicsDevice.Viewport;
        var fit = LetterboxMath.Fit(viewport.Width, viewport.Height);
        var mouse = Mouse.GetState();
        var (dx, dy) = fit.ScreenToDesign(mouse.X, mouse.Y);
        return new UiInputSnapshot(new Point(dx, dy), mouse.LeftButton == ButtonState.Pressed);
    }
}

public readonly record struct UiInputSnapshot(Point DesignPosition, bool PrimaryDown);
