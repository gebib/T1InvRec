using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Guards <see cref="SpriteFont" /> draw/measure calls against missing glyphs.
///     Positions are integer-snapped. Glyph-set lookup is cached per font so Filter does not
///     allocate when the string is already in the atlas.
/// </summary>
public static class SpriteFontText {
    private static readonly ConditionalWeakTable<SpriteFont, HashSet<char>> Glyphs = new();

    public static Vector2 Measure(SpriteFont font, string text, float scale = 1f, float extraTracking = 0f) {
        var previous = font.Spacing;
        font.Spacing = previous + NativeSpacing(scale, extraTracking);
        try {
            return font.MeasureString(Filter(font, text)) * scale;
        } finally {
            font.Spacing = previous;
        }
    }

    public static void Draw(
        SpriteBatch spriteBatch,
        SpriteFont font,
        string text,
        Vector2 position,
        Color color,
        float scale = 1f,
        float extraTracking = 0f) {
        var previous = font.Spacing;
        font.Spacing = previous + NativeSpacing(scale, extraTracking);
        try {
            spriteBatch.DrawString(
                font,
                Filter(font, text),
                UiSnap.Point(position),
                color,
                0f,
                Vector2.Zero,
                scale,
                SpriteEffects.None,
                0f);
        } finally {
            font.Spacing = previous;
        }
    }

    private static float NativeSpacing(float scale, float extraTracking) {
        if (extraTracking == 0f || scale <= 0f) {
            return 0f;
        }

        return extraTracking / scale;
    }

    public static string Filter(SpriteFont font, string text) {
        if (string.IsNullOrEmpty(text)) {
            return string.Empty;
        }

        var supported = Glyphs.GetValue(font, f => new HashSet<char>(f.Characters));
        var needsFilter = false;
        for (var i = 0; i < text.Length; i++) {
            var character = text[i];
            if (character is not ('\r' or '\n' or '\t') && !supported.Contains(character)) {
                needsFilter = true;
                break;
            }
        }

        if (!needsFilter) {
            return text;
        }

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
