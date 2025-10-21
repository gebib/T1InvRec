using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Guards <see cref="SpriteFont" /> draw/measure calls against missing glyphs.
/// </summary>
public static class SpriteFontText {
    public static Vector2 Measure(SpriteFont font, string text, float scale = 1f) {
        return font.MeasureString(Filter(font, text)) * scale;
    }

    public static void Draw(
        SpriteBatch spriteBatch,
        SpriteFont font,
        string text,
        Vector2 position,
        Color color,
        float scale = 1f) {
        spriteBatch.DrawString(font, Filter(font, text), position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

    public static string Filter(SpriteFont font, string text) {
        if (string.IsNullOrEmpty(text)) {
            return string.Empty;
        }

        var supported = new HashSet<char>(font.Characters);
        var fallback = ResolveFallback(font, supported);
        var builder = new StringBuilder(text.Length);

        foreach (var character in text) {
            if (character is '\r' or '\n' or '\t' || supported.Contains(character)) {
                builder.Append(character);
            } else {
                builder.Append(fallback);
            }
        }

        return builder.ToString();
    }

    private static char ResolveFallback(SpriteFont font, HashSet<char> supported) {
        if (font.DefaultCharacter is { } configured && supported.Contains(configured)) {
            return configured;
        }

        if (supported.Contains(' ')) {
            return ' ';
        }

        if (supported.Contains('?')) {
            return '?';
        }

        return supported.Count > 0 ? supported.First() : ' ';
    }
}
