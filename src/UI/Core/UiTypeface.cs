using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Orbitron via FontStashSharp, rasterized at the integer pixel size that matches a UI scale.
///     Tracking and line box come from <see cref="UiType"/> so they can be tuned in one place.
/// </summary>
public sealed class UiTypeface : IDisposable {
    public const float ReferenceSize = UiType.ReferenceSize;
    public const int MinPixels = UiType.MinPixels;
    public const int MaxPixels = UiType.MaxPixels;
    public const string RelativePath = "Fonts/Orbitron/Orbitron-Bold.ttf";

    private readonly FontSystem _fonts;
    private readonly Dictionary<int, SpriteFontBase> _cache = [];

    private UiTypeface(FontSystem fonts) {
        _fonts = fonts;
    }

    public static int PixelSize(float scale) {
        return Math.Clamp((int)MathF.Round(UiType.ReferenceSize * scale), UiType.MinPixels, UiType.MaxPixels);
    }

    /// <summary>Extra pixels inserted between glyphs (FontStashSharp characterSpacing).</summary>
    public static float TrackingPixels(float scale) {
        return PixelSize(scale) * UiType.TrackingEm;
    }

    /// <summary>Row height for stacked labels, including leading.</summary>
    public static float LineBox(float scale) {
        return PixelSize(scale) * UiType.LineHeightEm;
    }

    public static UiTypeface Load(string? contentRoot = null) {
        var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : contentRoot;
        var path = Path.Combine(root, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) {
            throw new FileNotFoundException("Missing Orbitron (player UI font).", path);
        }

        var fonts = new FontSystem(new FontSystemSettings {
            FontResolutionFactor = 1,
            KernelWidth = 0,
            KernelHeight = 0
        });
        fonts.AddFont(File.ReadAllBytes(path));
        TryAddSystemFallback(fonts);
        return new UiTypeface(fonts);
    }

    public Vector2 Measure(string text, float scale = 1f) {
        if (string.IsNullOrEmpty(text)) {
            return Vector2.Zero;
        }

        var font = Font(scale);
        return font.MeasureString(
            text,
            characterSpacing: TrackingPixels(scale),
            lineSpacing: ExtraLineSpacing(font, scale));
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 1f) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var font = Font(scale);
        spriteBatch.DrawString(
            font,
            text,
            UiSnap.Point(position),
            color,
            rotation: 0f,
            origin: Vector2.Zero,
            scale: null,
            layerDepth: 0f,
            characterSpacing: TrackingPixels(scale),
            lineSpacing: ExtraLineSpacing(font, scale));
    }

    public SpriteFontBase Font(float scale) {
        var px = PixelSize(scale);
        if (_cache.TryGetValue(px, out var font)) {
            return font;
        }

        font = _fonts.GetFont(px);
        _cache[px] = font;
        return font;
    }

    private static float ExtraLineSpacing(SpriteFontBase font, float scale) {
        return Math.Max(0f, LineBox(scale) - font.LineHeight);
    }

    public void Dispose() {
        _cache.Clear();
        _fonts.Dispose();
    }

    private static void TryAddSystemFallback(FontSystem fonts) {
        string[] candidates = [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttf"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "msyh.ttc"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "NotoSansSC-Regular.otf")
        ];
        foreach (var candidate in candidates) {
            if (!File.Exists(candidate)) {
                continue;
            }

            try {
                fonts.AddFont(File.ReadAllBytes(candidate));
                return;
            } catch {
                // TTC / unsupported outlines are skipped; Latin Orbitron still works.
            }
        }
    }
}
