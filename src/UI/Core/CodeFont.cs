using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Adobe Source Code Pro (SIL OFL) at 18px with line height 1. Debug terminal only.
///     Glyphs rasterize at native size (FontResolutionFactor 1) so Point/Linear sampling does not fringe.
/// </summary>
public sealed class CodeFont : IDisposable {
    public const float Size = 18f;
    public const float LineHeight = Size;
    public const string RelativePath = "Fonts/SourceCodePro/SourceCodePro-Regular.ttf";

    private readonly FontSystem _fontSystem;

    private CodeFont(FontSystem fontSystem, SpriteFontBase font) {
        _fontSystem = fontSystem;
        Font = font;
    }

    public SpriteFontBase Font { get; }

    public static CodeFont Load(string? contentRoot = null) {
        var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : contentRoot;
        var path = Path.Combine(root, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) {
            throw new FileNotFoundException("Missing Source Code Pro (debug terminal font).", path);
        }

        var fontSystem = new FontSystem(new FontSystemSettings {
            FontResolutionFactor = 1,
            KernelWidth = 0,
            KernelHeight = 0
        });
        fontSystem.AddFont(File.ReadAllBytes(path));
        var font = fontSystem.GetFont(Size);
        WarmAscii(font);
        return new CodeFont(fontSystem, font);
    }

    public Vector2 Measure(string text) {
        if (string.IsNullOrEmpty(text)) {
            return Vector2.Zero;
        }

        return Font.MeasureString(text);
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        spriteBatch.DrawString(Font, text, UiSnap.Point(position), color);
    }

    public void Dispose() {
        _fontSystem.Dispose();
    }

    private static void WarmAscii(SpriteFontBase font) {
        var chars = new char[95];
        for (var i = 0; i < chars.Length; i++) {
            chars[i] = (char)(32 + i);
        }

        font.MeasureString(new string(chars));
    }
}
