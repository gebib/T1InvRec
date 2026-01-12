using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Path for Signed Distance Field / MSDF glyphs.
///     Today SpriteFont + <see cref="UiSnap"/> is the live path. When an MSDF atlas ships,
///     bind <c>Shaders/UiSdf</c> here and draw through SpriteBatch with that Effect —
///     the vertex layout stays the MonoGame SpriteBatch stream (POSITION/COLOR/TEXCOORD).
/// </summary>
public sealed class UiSdfText {
    public const string ContentName = "Shaders/UiSdf";
    public const float DefaultPxRange = 8f;

    public Effect? Effect { get; private set; }
    public bool UseSdf { get; set; }

    public void Bind(Effect effect, float pxRange = DefaultPxRange) {
        Effect = effect;
        if (effect.Parameters["PxRange"] is { } range) {
            range.SetValue(pxRange);
        }

        if (effect.Parameters["UseSdf"] is { } flag) {
            flag.SetValue(UseSdf ? 1f : 0f);
        }
    }

    public void Draw(
        SpriteBatch spriteBatch,
        SpriteFont font,
        string text,
        Vector2 position,
        Color color,
        float scale = 1f) {
        SpriteFontText.Draw(spriteBatch, font, text, position, color, scale);
    }
}
