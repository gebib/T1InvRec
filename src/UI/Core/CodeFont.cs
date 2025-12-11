using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Adobe Source Code Pro (SIL OFL) at 18px with line height 1. Debug terminal only.
///     12px was too small at the 1:1 1080p frame; the old UI font (22px) was too large.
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
            FontResolutionFactor = 2,
            KernelWidth = 1,
            KernelHeight = 1
        });
        fontSystem.AddFont(File.ReadAllBytes(path));
        return new CodeFont(fontSystem, fontSystem.GetFont(Size));
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        spriteBatch.DrawString(Font, text, position, color);
    }

    public void Dispose() {
        _fontSystem.Dispose();
    }
}
