using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Color-emoji rasters for chat and fields. Prefers the OS color-emoji face (Segoe UI Emoji
///     on Windows) so glyphs keep their native palette; OFL Noto COLRv1 is the portable fallback.
///     Outline Noto Emoji stays in FontStashSharp when a color face cannot paint the cluster.
/// </summary>
public sealed class UiColorEmoji : IDisposable {
    public const string BundledRelativePath = "Fonts/NotoColorEmoji/Noto-COLRv1.ttf";
    public const int SuperSample = 8;
    public const int PaintMin = 96;
    public const int PaintMax = 256;

    private readonly Dictionary<(string Grapheme, int Px), Texture2D> _textures = [];
    private readonly Dictionary<(string Grapheme, int Px), Vector2> _size = [];
    private readonly string? _contentRoot;
    private SKTypeface? _face;
    private bool _tried;

    public UiColorEmoji(string? contentRoot = null) {
        _contentRoot = contentRoot;
    }

    public static IEnumerable<string> CandidatePaths(string? contentRoot = null) {
        var fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        if (!string.IsNullOrEmpty(fonts)) {
            yield return Path.Combine(fonts, "seguiemj.ttf");
            yield return Path.Combine(fonts, "SegoeUIEmoji.ttf");
        }

        var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : contentRoot;
        yield return Path.Combine(root, BundledRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    public static bool FontFileExists(string? contentRoot = null) {
        return CandidatePaths(contentRoot).Any(File.Exists);
    }

    /// <summary>True when the color face painted a non-grey pixel (yellow faces, flags, …).</summary>
    public static bool SampleHasChromaticInk(string grapheme, int px = 64, string? contentRoot = null) {
        return SampleOpaqueToneCount(grapheme, px, contentRoot) > 0 && HasChroma(grapheme, px, contentRoot);
    }

    /// <summary>Distinct opaque RGB samples. COLR lighting uses many tones; a flat fill uses a handful.</summary>
    public static int SampleOpaqueToneCount(string grapheme, int px = 64, string? contentRoot = null) {
        using var probe = new UiColorEmoji(contentRoot);
        if (!probe.TryPaint(grapheme, px, out var bitmap, out _)) {
            return 0;
        }

        try {
            var tones = new HashSet<int>();
            foreach (var pixel in bitmap.Pixels) {
                if (pixel.Alpha < 32) {
                    continue;
                }

                tones.Add((pixel.Red << 16) | (pixel.Green << 8) | pixel.Blue);
            }

            return tones.Count;
        } finally {
            bitmap.Dispose();
        }
    }

    private static bool HasChroma(string grapheme, int px, string? contentRoot) {
        using var probe = new UiColorEmoji(contentRoot);
        if (!probe.TryPaint(grapheme, px, out var bitmap, out _)) {
            return false;
        }

        try {
            foreach (var pixel in bitmap.Pixels) {
                if (pixel.Alpha < 32) {
                    continue;
                }

                var max = Math.Max(pixel.Red, Math.Max(pixel.Green, pixel.Blue));
                var min = Math.Min(pixel.Red, Math.Min(pixel.Green, pixel.Blue));
                if (max - min > 40) {
                    return true;
                }
            }

            return false;
        } finally {
            bitmap.Dispose();
        }
    }

    public float Measure(string grapheme, int px) {
        if (string.IsNullOrEmpty(grapheme) || px < 1) {
            return 0f;
        }

        var key = (grapheme, px);
        if (_size.TryGetValue(key, out var size)) {
            return size.X;
        }

        if (!TryPaint(grapheme, px, out var bitmap, out var painted)) {
            _size[key] = Vector2.Zero;
            return 0f;
        }

        bitmap.Dispose();
        _size[key] = painted;
        return painted.X;
    }

    public bool TryDraw(
        SpriteBatch spriteBatch,
        string grapheme,
        Vector2 position,
        int px,
        byte alpha) {
        if (string.IsNullOrEmpty(grapheme) || px < 1 || alpha == 0) {
            return false;
        }

        var key = (grapheme, px);
        if (!_textures.TryGetValue(key, out var texture)) {
            if (!TryPaint(grapheme, px, out var bitmap, out var painted)) {
                _size[key] = Vector2.Zero;
                return false;
            }

            texture = ToTexture(spriteBatch.GraphicsDevice, bitmap);
            bitmap.Dispose();
            _textures[key] = texture;
            _size[key] = painted;
        }

        var stored = _size[key];
        if (stored.X < 0.5f || stored.Y < 0.5f) {
            return false;
        }

        var tint = Color.White * (alpha / 255f);
        spriteBatch.Draw(
            texture,
            new Vector2(MathF.Round(position.X), MathF.Round(position.Y)),
            tint);
        return true;
    }

    public float CachedWidth(string grapheme, int px) {
        return _size.TryGetValue((grapheme, px), out var size) ? size.X : Measure(grapheme, px);
    }

    public float CachedHeight(string grapheme, int px) {
        if (_size.TryGetValue((grapheme, px), out var size) && size.Y > 0.5f) {
            return size.Y;
        }

        Measure(grapheme, px);
        return _size.TryGetValue((grapheme, px), out size) ? size.Y : px;
    }

    private bool TryPaint(string grapheme, int displayPx, out SKBitmap bitmap, out Vector2 size) {
        bitmap = null!;
        size = Vector2.Zero;
        var face = Face();
        if (face is null) {
            return false;
        }

        var paintPx = PaintPx(displayPx);
        using var font = new SKFont {
            Typeface = face,
            Size = paintPx,
            Edging = SKFontEdging.Antialias,
            Subpixel = false,
            Hinting = SKFontHinting.None,
            LinearMetrics = true,
            EmbeddedBitmaps = false,
            BaselineSnap = false,
            ForceAutoHinting = false
        };
        using var paint = new SKPaint {
            IsAntialias = true,
            SubpixelText = false,
            LcdRenderText = false,
            IsAutohinted = false,
            HintingLevel = SKPaintHinting.NoHinting,
            FilterQuality = SKFilterQuality.High,
            Color = SKColors.White,
            Style = SKPaintStyle.Fill
        };

        var bounds = default(SKRect);
        paint.Typeface = face;
        paint.TextSize = paintPx;
        paint.MeasureText(grapheme, ref bounds);
        if (bounds.Width < 0.5f || bounds.Height < 0.5f) {
            return false;
        }

        var pad = Math.Max(4f, paintPx * 0.06f);
        var w = Math.Max(1, (int)MathF.Ceiling(bounds.Width + pad * 2f));
        var h = Math.Max(1, (int)MathF.Ceiling(bounds.Height + pad * 2f));
        using var hi = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(hi)) {
            canvas.Clear(SKColors.Transparent);
            canvas.DrawText(grapheme, pad - bounds.Left, pad - bounds.Top, font, paint);
        }

        var opaque = 0;
        var pixels = hi.Pixels;
        for (var i = 0; i < pixels.Length; i++) {
            if (pixels[i].Alpha > 8) {
                opaque++;
            }
        }

        if (opaque < 4) {
            return false;
        }

        bitmap = Downsample(hi, displayPx, paintPx);
        size = new Vector2(bitmap.Width, bitmap.Height);
        return true;
    }

    private SKTypeface? Face() {
        if (_tried) {
            return _face;
        }

        _tried = true;
        foreach (var path in CandidatePaths(_contentRoot)) {
            if (!File.Exists(path)) {
                continue;
            }

            _face = SKTypeface.FromFile(path);
            if (_face is not null) {
                return _face;
            }
        }

        return null;
    }

    private static int PaintPx(int displayPx) {
        return Math.Clamp(Math.Max(displayPx, 1) * SuperSample, PaintMin, PaintMax);
    }

    private static SKBitmap Downsample(SKBitmap hi, int displayPx, int paintPx) {
        if (paintPx <= displayPx || hi.Width <= displayPx) {
            return hi.Copy();
        }

        var scale = displayPx / (float)paintPx;
        var dw = Math.Max(1, (int)MathF.Round(hi.Width * scale));
        var dh = Math.Max(1, (int)MathF.Round(hi.Height * scale));
        var lo = new SKBitmap(new SKImageInfo(dw, dh, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(lo);
        canvas.Clear(SKColors.Transparent);
        using var paint = new SKPaint {
            IsAntialias = true,
            FilterQuality = SKFilterQuality.High
        };
        canvas.DrawBitmap(hi, SKRect.Create(hi.Width, hi.Height), SKRect.Create(dw, dh), paint);
        return lo;
    }

    private static Texture2D ToTexture(GraphicsDevice device, SKBitmap bitmap) {
        var tex = new Texture2D(device, bitmap.Width, bitmap.Height, false, SurfaceFormat.Color);
        var pixels = bitmap.Pixels;
        var packed = new Color[pixels.Length];
        for (var i = 0; i < pixels.Length; i++) {
            var p = pixels[i];
            packed[i] = new Color(p.Red, p.Green, p.Blue, p.Alpha);
        }

        tex.SetData(packed);
        return tex;
    }

    public void Dispose() {
        foreach (var tex in _textures.Values) {
            tex.Dispose();
        }

        _textures.Clear();
        _size.Clear();
        _face?.Dispose();
        _face = null;
    }
}
