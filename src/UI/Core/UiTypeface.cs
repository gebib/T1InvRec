using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;

namespace T1InvRec.UI.Core;

/// <summary>
///     Player UI typeface stack via FontStashSharp, rasterized at integer pixel sizes.
///     Every bundled TTF is SIL OFL (commercially free). Orbitron Bold is the Latin face.
///     Missing glyphs fall through OFL companions (Exo 2, Noto Sans LGC, SC/JP/KR, Arabic,
///     Hebrew, Thai, Devanagari, Bengali, Tamil, Georgian, Armenian, Ethiopic, Symbols 2).
///     Metrics are grouped by typeface in <see cref="UiType.Face"/>; per-language knobs live in
///     <see cref="UiType.Locale"/>. HarfBuzz shapes Arabic joining and mixed LTR/RTL nicknames and chat.
/// </summary>
public sealed class UiTypeface : IDisposable {
    public const float ReferenceSize = UiType.ReferenceSize;
    public const int MinPixels = UiType.MinPixels;
    public const int MaxPixels = UiType.MaxPixels;
    public const string RelativePath = "Fonts/Orbitron/Orbitron-Bold.ttf";

    public static readonly string[] FallbackRelativePaths = [
        "Fonts/Exo2/Exo2-Bold.ttf",
        "Fonts/NotoSans/NotoSans-Bold.ttf",
        "Fonts/NotoSansSC/NotoSansSC-Bold.ttf",
        "Fonts/NotoSansJP/NotoSansJP-Bold.ttf",
        "Fonts/NotoSansKR/NotoSansKR-Bold.ttf",
        "Fonts/NotoSansArabic/NotoSansArabic-Bold.ttf",
        "Fonts/NotoSansHebrew/NotoSansHebrew-Bold.ttf",
        "Fonts/NotoSansThai/NotoSansThai-Bold.ttf",
        "Fonts/NotoSansDevanagari/NotoSansDevanagari-Bold.ttf",
        "Fonts/NotoSansBengali/NotoSansBengali-Bold.ttf",
        "Fonts/NotoSansTamil/NotoSansTamil-Bold.ttf",
        "Fonts/NotoSansGeorgian/NotoSansGeorgian-Bold.ttf",
        "Fonts/NotoSansArmenian/NotoSansArmenian-Bold.ttf",
        "Fonts/NotoSansEthiopic/NotoSansEthiopic-Bold.ttf",
        "Fonts/NotoSansSymbols2/NotoSansSymbols2-Regular.ttf"
    ];

    private readonly FontSystem _fonts;
    private readonly Dictionary<int, SpriteFontBase> _cache = [];
    private readonly Dictionary<(int Px, UiScript Script), (float Top, float Bottom)> _ink = [];

    private UiTypeface(FontSystem fonts) {
        _fonts = fonts;
    }

    public static int PixelSize(float scale) {
        return PixelSize(scale, scriptEm: 1f);
    }

    public static int PixelSize(float scale, float scriptEm) {
        return Math.Clamp(
            (int)MathF.Round(UiType.ReferenceSize * scale * scriptEm),
            UiType.MinPixels,
            UiType.MaxPixels);
    }

    /// <summary>
    ///     Strongest non-Latin script in the string. Used for size / tracking / leading.
    ///     Chat and nicknames mix Latin prefixes with typed native copy.
    ///     Japanese locale maps kanji-only runs to the JP face instead of SC.
    /// </summary>
    public static UiScript ScriptOf(string text) {
        return ScriptOf(text, UiType.ActiveLocale);
    }

    public static UiScript ScriptOf(string text, string locale) {
        var script = DetectScript(text);
        if (script == UiScript.Cjk && locale.Equals("ja", StringComparison.OrdinalIgnoreCase)) {
            return UiScript.Japanese;
        }

        return script;
    }

    private static UiScript DetectScript(string text) {
        var cyrillic = false;
        var han = false;
        foreach (var character in text) {
            if (IsEthiopic(character)) {
                return UiScript.Ethiopic;
            }

            if (IsArabic(character)) {
                return UiScript.Arabic;
            }

            if (IsHangul(character)) {
                return UiScript.Hangul;
            }

            if (IsKana(character)) {
                return UiScript.Japanese;
            }

            if (IsExtended(character)) {
                return UiScript.Extended;
            }

            if (IsHan(character)) {
                han = true;
            } else if (IsCyrillic(character)) {
                cyrillic = true;
            }
        }

        if (han) {
            return UiScript.Cjk;
        }

        return cyrillic ? UiScript.Cyrillic : UiScript.Latin;
    }

    public static float ScriptSize(string text) {
        return Tune(ScriptOf(text)).SizeEm;
    }

    public static UiTypeTune Tune(string text) {
        return Tune(ScriptOf(text));
    }

    public static UiTypeTune Tune(UiScript script) {
        var face = UiType.Face.Of(script);
        return UiType.Locale.Apply(UiType.ActiveLocale, script, face);
    }

    /// <summary>Extra pixels inserted between glyphs (FontStashSharp characterSpacing).</summary>
    public static float TrackingPixels(float scale) {
        return PixelSize(scale) * UiType.TrackingEm;
    }

    public static float TrackingPixels(float scale, string text) {
        var tune = Tune(text);
        return PixelSize(scale, tune.SizeEm) * tune.TrackingEm;
    }

    /// <summary>Row height for stacked labels, including leading.</summary>
    public static float LineBox(float scale) {
        return PixelSize(scale) * UiType.LineHeightEm;
    }

    public static float LineBox(float scale, string text) {
        var tune = Tune(text);
        return PixelSize(scale, tune.SizeEm) * tune.LineHeightEm;
    }

    public static UiTypeface Load(string? contentRoot = null) {
        var root = string.IsNullOrWhiteSpace(contentRoot) ? ContentPaths.ResolveContentRoot() : contentRoot;
        var path = Combine(root, RelativePath);
        if (!File.Exists(path)) {
            throw new FileNotFoundException("Missing Orbitron (player UI font).", path);
        }

        var shaper = new HarfBuzzTextShaper { EnableBiDi = true };
        var fonts = new FontSystem(new FontSystemSettings {
            FontResolutionFactor = 1,
            KernelWidth = 0,
            KernelHeight = 0,
            TextShaper = shaper
        });
        void Add(byte[] data) {
            fonts.AddFont(data);
            shaper.RegisterTtfFont(data);
        }

        Add(File.ReadAllBytes(path));
        foreach (var relative in FallbackRelativePaths) {
            var fallback = Combine(root, relative);
            if (!File.Exists(fallback)) {
                throw new FileNotFoundException("Missing player UI fallback font.", fallback);
            }

            Add(File.ReadAllBytes(fallback));
        }

        return new UiTypeface(fonts);
    }

    /// <summary>
    ///     Ink top/bottom relative to a Draw origin, for selection/caret. Probe matches the
    ///     line's script so CJK/Cyrillic use the same face as the glyphs on screen.
    /// </summary>
    public void InkVertical(float scale, string text, out float top, out float bottom) {
        var sample = string.IsNullOrEmpty(text) ? UiDraw.TextSelectProbe : text;
        var script = ScriptOf(sample);
        var px = PixelSize(scale, Tune(script).SizeEm);
        if (_ink.TryGetValue((px, script), out var cached)) {
            top = cached.Top;
            bottom = cached.Bottom;
            return;
        }

        var font = Font(scale, sample);
        UiDraw.InkVertical(
            font,
            out top,
            out bottom,
            TrackingPixels(scale, sample),
            ExtraLineSpacing(font, scale, sample),
            InkProbe(script));
        _ink[(px, script)] = (top, bottom);
    }

    private static string InkProbe(UiScript script) {
        return script switch {
            UiScript.Cyrillic => "Ну",
            UiScript.Cjk => "字",
            UiScript.Japanese => "あ",
            UiScript.Hangul => "한",
            UiScript.Arabic => "غ",
            UiScript.Ethiopic => "ሀ",
            UiScript.Extended => "Αก",
            _ => UiDraw.TextSelectProbe
        };
    }

    public Vector2 Measure(string text, float scale = 1f) {
        if (string.IsNullOrEmpty(text)) {
            return Vector2.Zero;
        }

        var font = Font(scale, text);
        return font.MeasureString(
            text,
            characterSpacing: TrackingPixels(scale, text),
            lineSpacing: ExtraLineSpacing(font, scale, text));
    }

    public void Draw(SpriteBatch spriteBatch, string text, Vector2 position, Color color, float scale = 1f) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var font = Font(scale, text);
        spriteBatch.DrawString(
            font,
            text,
            UiSnap.Point(position),
            color,
            rotation: 0f,
            origin: Vector2.Zero,
            scale: null,
            layerDepth: 0f,
            characterSpacing: TrackingPixels(scale, text),
            lineSpacing: ExtraLineSpacing(font, scale, text));
    }

    public SpriteFontBase Font(float scale) {
        return Font(scale, scriptEm: 1f);
    }

    public SpriteFontBase Font(float scale, string text) {
        return Font(scale, ScriptSize(text));
    }

    private SpriteFontBase Font(float scale, float scriptEm) {
        var px = PixelSize(scale, scriptEm);
        if (_cache.TryGetValue(px, out var font)) {
            return font;
        }

        font = _fonts.GetFont(px);
        _cache[px] = font;
        return font;
    }

    private static bool IsCyrillic(char character) {
        return character is >= '\u0400' and <= '\u04FF';
    }

    private static bool IsHan(char character) {
        return character is >= '\u3400' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\u3000' and <= '\u303F';
    }

    private static bool IsKana(char character) {
        return character is >= '\u3040' and <= '\u30FF'
            or >= '\u31F0' and <= '\u31FF'
            or >= '\uFF66' and <= '\uFF9D';
    }

    private static bool IsHangul(char character) {
        return character is >= '\uAC00' and <= '\uD7AF'
            or >= '\u1100' and <= '\u11FF'
            or >= '\u3130' and <= '\u318F';
    }

    private static bool IsArabic(char character) {
        return character is >= '\u0600' and <= '\u06FF'
            or >= '\u0750' and <= '\u077F'
            or >= '\u08A0' and <= '\u08FF'
            or >= '\uFB50' and <= '\uFDFF'
            or >= '\uFE70' and <= '\uFEFF';
    }

    private static bool IsExtended(char character) {
        return character is >= '\u0370' and <= '\u03FF'
            or >= '\u1F00' and <= '\u1FFF'
            or >= '\u0530' and <= '\u058F'
            or >= '\u0590' and <= '\u05FF'
            or >= '\u0900' and <= '\u097F'
            or >= '\u0980' and <= '\u09FF'
            or >= '\u0B80' and <= '\u0BFF'
            or >= '\u0E00' and <= '\u0E7F'
            or >= '\u10A0' and <= '\u10FF'
            or >= '\u1C90' and <= '\u1CBF'
            or >= '\u2D00' and <= '\u2D2F';
    }

    private static bool IsEthiopic(char character) {
        return character is >= '\u1200' and <= '\u137F'
            or >= '\u1380' and <= '\u139F'
            or >= '\u2D80' and <= '\u2DDF'
            or >= '\uAB00' and <= '\uAB2F';
    }

    private static float ExtraLineSpacing(SpriteFontBase font, float scale, string text) {
        return Math.Max(0f, LineBox(scale, text) - font.LineHeight);
    }

    private static string Combine(string root, string relative) {
        return Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
    }

    public void Dispose() {
        _cache.Clear();
        _ink.Clear();
        _fonts.Dispose();
    }
}
