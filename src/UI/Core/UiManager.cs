using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Owns the UI GPU objects that every widget draws through: the 1×1 white pixel,
///     SpriteBatch sampler policy, optional SDF effect, and design-space transform.
/// </summary>
public sealed class UiManager {
    public UiManager(
        GraphicsDevice graphicsDevice,
        SpriteBatch spriteBatch,
        SpriteFont font,
        Texture2D pixel,
        Effect? sdfEffect = null) {
        GraphicsDevice = graphicsDevice;
        SpriteBatch = spriteBatch;
        Font = font;
        Pixel = pixel;
        SdfEffect = sdfEffect;
        if (SdfEffect is not null) {
            SdfText.Bind(SdfEffect);
        }
    }

    public GraphicsDevice GraphicsDevice { get; }
    public SpriteBatch SpriteBatch { get; }
    public SpriteFont Font { get; }
    public Texture2D Pixel { get; }
    public Effect? SdfEffect { get; }
    public UiSdfText SdfText { get; } = new();

    public Matrix DesignTransform(float scale, Point offset) {
        return Matrix.CreateScale(scale, scale, 1f) * Matrix.CreateTranslation(offset.X, offset.Y, 0f);
    }

    public void Begin(float scale, Point offset, Effect? effect = null) {
        UiBatch.Begin(SpriteBatch, DesignTransform(scale, offset), effect ?? SdfEffect);
    }

    public void End() {
        UiBatch.End(SpriteBatch);
    }
}
