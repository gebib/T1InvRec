using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace T1InvRec.UI.Core;

/// <summary>
///     Shared draw/input state for all player-facing UI screens and widgets.
///     Layout coordinates use a 1920×1080 design space; <see cref="Scale" /> maps to the back buffer.
/// </summary>
public sealed class UiContext {
    public const int DesignWidth = 1920;
    public const int DesignHeight = 1080;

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

    public void BeginFrame() {
        var viewport = GraphicsDevice.Viewport;
        Scale = Math.Min(
            viewport.Width / (float)DesignWidth,
            viewport.Height / (float)DesignHeight);

        var scaledW = (int)(DesignWidth * Scale);
        var scaledH = (int)(DesignHeight * Scale);
        DesignOffset = new Point(
            (viewport.Width - scaledW) / 2,
            (viewport.Height - scaledH) / 2);

        SpriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.PointClamp,
            transformMatrix: Matrix.CreateTranslation(DesignOffset.X, DesignOffset.Y, 0)
                             * Matrix.CreateScale(Scale, Scale, 1f));
    }

    public void EndFrame() {
        SpriteBatch.End();
    }

    public Rectangle ToDesign(Rectangle screenBounds) {
        return new Rectangle(
            (int)((screenBounds.X - DesignOffset.X) / Scale),
            (int)((screenBounds.Y - DesignOffset.Y) / Scale),
            (int)(screenBounds.Width / Scale),
            (int)(screenBounds.Height / Scale));
    }

    public UiInputSnapshot CaptureInput() {
        var mouse = Mouse.GetState();
        var designPoint = new Point(
            (int)((mouse.X - DesignOffset.X) / Scale),
            (int)((mouse.Y - DesignOffset.Y) / Scale));

        return new UiInputSnapshot(designPoint, mouse.LeftButton == ButtonState.Pressed);
    }
}

public readonly record struct UiInputSnapshot(Point DesignPosition, bool PrimaryDown);
