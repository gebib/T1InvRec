namespace T1InvRec.UI.Core;

/// <summary>
///     Named scales plus typeface-grouped metrics for FontStashSharp.
///     Change the numbers on a <see cref="Face"/> group to retune every language that uses that TTF.
///     Change a nested class under <see cref="Locale"/> only when one language must differ from its group.
///     Defaults match the Figma lobby (chat sample: Bold 14 / line 23 / letter-spacing 10%).
/// </summary>
public static class UiType {
    /// <summary>
    ///     BCP 47 code of the active globe locale. The localization bridge writes this so
    ///     <see cref="Locale"/> overrides apply without UI.Core taking a dependency on the bridge.
    /// </summary>
    public static string ActiveLocale { get; set; } = "en";

    /// <summary>Figma chat sample size. Captions and clamped small scales land here.</summary>
    public const float SampleSize = 14f;

    /// <summary>Figma chat sample line height at <see cref="SampleSize"/>.</summary>
    public const float SampleLineHeight = 23f;

    /// <summary>
    ///     Pixel size at scale 1.0. Screen calls pass a scale relative to this.
    ///     24px is a typical UI title; buttons use <see cref="Label"/>.
    /// </summary>
    public const float ReferenceSize = 24f;

    /// <summary>Never rasterize below the Figma chat size — Orbitron falls apart smaller.</summary>
    public const int MinPixels = (int)SampleSize;

    public const int MaxPixels = 72;

    /// <summary>
    ///     Extra letter-spacing as a fraction of raster size. Figma's "Letter spacing 10%" is 0.10em
    ///     (10% of font size, ~1.4px at 14px). Latin default; script faces override via <see cref="Face"/>.
    /// </summary>
    public const float TrackingEm = Face.Orbitron.TrackingEm;

    /// <summary>Line box as a multiple of raster size. Figma chat is 23 / 14 ≈ 1.64.</summary>
    public const float LineHeightEm = Face.Orbitron.LineHeightEm;

    /// <summary>Named scales relative to <see cref="ReferenceSize"/>.</summary>
    public const float Caption = SampleSize / ReferenceSize; // 14px — Figma chat / lists

    public const float Small = 16f / ReferenceSize; // 16px

    public const float Body = 18f / ReferenceSize; // 18px

    public const float Callout = 20f / ReferenceSize; // 20px — section headers

    public const float Label = 1f; // 24px — primary buttons

    public const float Title = 28f / ReferenceSize; // 28px

    public const float Display = 32f / ReferenceSize; // 32px

    /// <summary>
    ///     One knob set per shipped SIL OFL TTF. Languages that share a face share these numbers.
    ///     SizeEm is versus Orbitron at the same named scale (taller em boxes otherwise look small).
    /// </summary>
    public static class Face {
        /// <summary>
        ///     Orbitron Bold — player UI Latin.
        ///     Globe locales: English, German, Spanish, Portuguese (Brazil), French, Italian, Polish, Turkish, Czech.
        ///     Polish / Turkish / Czech letters Orbitron lacks fall through Exo 2 glyphs but still use these metrics
        ///     unless that locale's class under <see cref="Locale"/> overrides them.
        /// </summary>
        public static class Orbitron {
            public const float SizeEm = 1f;
            public const float TrackingEm = 0.10f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Exo 2 Bold — Cyrillic UI (Russian, Ukrainian) and Latin-extended fallback glyphs.
        /// </summary>
        public static class Exo2 {
            public const float SizeEm = 1.26f;
            public const float TrackingEm = 0.10f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans SC Bold — Simplified Chinese globe locale, and Han when no kana is present.
        ///     Ideographs already carry width; drop TrackingEm toward 0 if gaps look wide.
        /// </summary>
        public static class NotoSansSc {
            public const float SizeEm = 1.16f;
            public const float TrackingEm = 0.10f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans JP Bold — Japanese globe locale (hiragana, katakana, Japanese kanji).
        /// </summary>
        public static class NotoSansJp {
            public const float SizeEm = 1.16f;
            public const float TrackingEm = 0.04f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans KR Bold — Korean globe locale (Hangul).
        /// </summary>
        public static class NotoSansKr {
            public const float SizeEm = 1.16f;
            public const float TrackingEm = 0.02f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans Arabic Bold — chat / nicknames only (not a globe locale).
        ///     Keep tracking at 0 so HarfBuzz joining is not pulled apart.
        /// </summary>
        public static class NotoSansArabic {
            public const float SizeEm = 1.18f;
            public const float TrackingEm = 0f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans Ethiopic Bold — Amharic (Fidel) chat / nicknames only (not a globe locale).
        /// </summary>
        public static class NotoSansEthiopic {
            public const float SizeEm = 1.20f;
            public const float TrackingEm = 0.06f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Noto Sans (LGC) and extra chat scripts (Greek, Hebrew, Thai, Indic, …).
        ///     Tracking stays at 0 so combining marks and RTL runs are not pulled apart.
        /// </summary>
        public static class NotoSans {
            public const float SizeEm = 1.16f;
            public const float TrackingEm = 0f;
            public const float LineHeightEm = SampleLineHeight / SampleSize;
        }

        /// <summary>
        ///     Color emoji (Segoe / Noto COLR) and Noto Emoji outline fallback.
        ///     SizeEm matches Orbitron cap height; line box stays the Latin chat row.
        /// </summary>
        public static class Emoji {
            public const float SizeEm = 1.5f;
            public const float TrackingEm = 0.02f;
            public const float LineHeightEm = SampleLineHeight / (SampleSize * SizeEm);
        }

        /// <summary>
        ///     Noto Sans Symbols 2 — arrows, math, geometric, dingbats.
        ///     Regular-weight symbols look tiny next to Orbitron Bold at the same px.
        /// </summary>
        public static class Symbols {
            public const float SizeEm = 1.48f;
            public const float TrackingEm = 0.04f;
            public const float LineHeightEm = SampleLineHeight / (SampleSize * SizeEm);
        }

        public static UiTypeTune Of(UiScript script) {
            return script switch {
                UiScript.Ethiopic => Tune(NotoSansEthiopic.SizeEm, NotoSansEthiopic.TrackingEm, NotoSansEthiopic.LineHeightEm),
                UiScript.Arabic => Tune(NotoSansArabic.SizeEm, NotoSansArabic.TrackingEm, NotoSansArabic.LineHeightEm),
                UiScript.Hangul => Tune(NotoSansKr.SizeEm, NotoSansKr.TrackingEm, NotoSansKr.LineHeightEm),
                UiScript.Japanese => Tune(NotoSansJp.SizeEm, NotoSansJp.TrackingEm, NotoSansJp.LineHeightEm),
                UiScript.Cjk => Tune(NotoSansSc.SizeEm, NotoSansSc.TrackingEm, NotoSansSc.LineHeightEm),
                UiScript.Cyrillic => Tune(Exo2.SizeEm, Exo2.TrackingEm, Exo2.LineHeightEm),
                UiScript.Extended => Tune(NotoSans.SizeEm, NotoSans.TrackingEm, NotoSans.LineHeightEm),
                UiScript.Emoji => Tune(Emoji.SizeEm, Emoji.TrackingEm, Emoji.LineHeightEm),
                UiScript.Symbols => Tune(Symbols.SizeEm, Symbols.TrackingEm, Symbols.LineHeightEm),
                _ => Tune(Orbitron.SizeEm, Orbitron.TrackingEm, Orbitron.LineHeightEm)
            };
        }

        private static UiTypeTune Tune(float sizeEm, float trackingEm, float lineHeightEm) {
            return new UiTypeTune(sizeEm, trackingEm, lineHeightEm);
        }
    }

    /// <summary>
    ///     Per-language knobs. Leave <see cref="Override.SizeEm"/> / TrackingEm / LineHeightEm null to inherit
    ///     the typeface group from <see cref="Face"/>. Set a number only when that language needs its own look.
    /// </summary>
    public static class Locale {
        /// <summary>Optional replacement for one metric. Null = keep the typeface-group value.</summary>
        public readonly record struct Override(float? SizeEm, float? TrackingEm, float? LineHeightEm) {
            public static readonly Override Inherit = new(null, null, null);

            public UiTypeTune Apply(UiTypeTune face) {
                return new UiTypeTune(
                    SizeEm ?? face.SizeEm,
                    TrackingEm ?? face.TrackingEm,
                    LineHeightEm ?? face.LineHeightEm);
            }
        }

        public static UiTypeTune Apply(string locale, UiScript script, UiTypeTune face) {
            var code = locale.Trim();
            if (code.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)) {
                return script == UiScript.Cjk ? ZhHans.Han.Apply(face) : face;
            }

            return code.ToLowerInvariant() switch {
                "en" => script == UiScript.Latin ? En.Latin.Apply(face) : face,
                "de" => script == UiScript.Latin ? De.Latin.Apply(face) : face,
                "es" => script == UiScript.Latin ? Es.Latin.Apply(face) : face,
                "pt-br" => script == UiScript.Latin ? PtBr.Latin.Apply(face) : face,
                "fr" => script == UiScript.Latin ? Fr.Latin.Apply(face) : face,
                "it" => script == UiScript.Latin ? It.Latin.Apply(face) : face,
                "pl" => script == UiScript.Latin ? Pl.Latin.Apply(face) : face,
                "tr" => script == UiScript.Latin ? Tr.Latin.Apply(face) : face,
                "cs" => script == UiScript.Latin ? Cs.Latin.Apply(face) : face,
                "ru" => script == UiScript.Cyrillic ? Ru.Cyrillic.Apply(face) : face,
                "uk" => script == UiScript.Cyrillic ? Uk.Cyrillic.Apply(face) : face,
                "ja" => script is UiScript.Japanese or UiScript.Cjk ? Ja.Japanese.Apply(face) : face,
                "ko" => script == UiScript.Hangul ? Ko.Hangul.Apply(face) : face,
                _ => face
            };
        }

        /// <summary>English — Face.Orbitron.</summary>
        public static class En {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>German — Face.Orbitron.</summary>
        public static class De {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Spanish — Face.Orbitron.</summary>
        public static class Es {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Portuguese (Brazil) — Face.Orbitron.</summary>
        public static class PtBr {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>French — Face.Orbitron.</summary>
        public static class Fr {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Italian — Face.Orbitron.</summary>
        public static class It {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>
        ///     Polish — Face.Orbitron (ą ę ł ń ś ź ż come from Exo 2 glyphs).
        ///     Example to tighten tracking: <c>Latin = new(null, 0.08f, null);</c>
        /// </summary>
        public static class Pl {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Turkish — Face.Orbitron (ğ ı ş İ from Exo 2 glyphs).</summary>
        public static class Tr {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Czech — Face.Orbitron (č ď ě ň ř ť ů from Exo 2 glyphs).</summary>
        public static class Cs {
            public static readonly Override Latin = Override.Inherit;
        }

        /// <summary>Russian — Face.Exo2.</summary>
        public static class Ru {
            public static readonly Override Cyrillic = Override.Inherit;
        }

        /// <summary>
        ///     Ukrainian — Face.Exo2, same group as Russian.
        ///     Differ from Russian here if і/ї/є/ґ need a different size or leading.
        /// </summary>
        public static class Uk {
            public static readonly Override Cyrillic = Override.Inherit;
        }

        /// <summary>Simplified Chinese — Face.NotoSansSc.</summary>
        public static class ZhHans {
            public static readonly Override Han = Override.Inherit;
        }

        /// <summary>Japanese — Face.NotoSansJp. Also applied to kanji-only strings while this locale is active.</summary>
        public static class Ja {
            public static readonly Override Japanese = Override.Inherit;
        }

        /// <summary>Korean — Face.NotoSansKr.</summary>
        public static class Ko {
            public static readonly Override Hangul = Override.Inherit;
        }
    }

    /// <summary>Alias of <see cref="Face.Exo2"/> so existing call sites keep compiling.</summary>
    public static class Cyrillic {
        public const float SizeEm = Face.Exo2.SizeEm;
        public const float TrackingEm = Face.Exo2.TrackingEm;
        public const float LineHeightEm = Face.Exo2.LineHeightEm;
    }

    /// <summary>Alias of <see cref="Face.NotoSansSc"/>.</summary>
    public static class Cjk {
        public const float SizeEm = Face.NotoSansSc.SizeEm;
        public const float TrackingEm = Face.NotoSansSc.TrackingEm;
        public const float LineHeightEm = Face.NotoSansSc.LineHeightEm;
    }

    /// <summary>Alias of <see cref="Face.NotoSansJp"/>.</summary>
    public static class Japanese {
        public const float SizeEm = Face.NotoSansJp.SizeEm;
        public const float TrackingEm = Face.NotoSansJp.TrackingEm;
        public const float LineHeightEm = Face.NotoSansJp.LineHeightEm;
    }

    /// <summary>Alias of <see cref="Face.NotoSansKr"/>.</summary>
    public static class Hangul {
        public const float SizeEm = Face.NotoSansKr.SizeEm;
        public const float TrackingEm = Face.NotoSansKr.TrackingEm;
        public const float LineHeightEm = Face.NotoSansKr.LineHeightEm;
    }

    /// <summary>Alias of <see cref="Face.NotoSansArabic"/>.</summary>
    public static class Arabic {
        public const float SizeEm = Face.NotoSansArabic.SizeEm;
        public const float TrackingEm = Face.NotoSansArabic.TrackingEm;
        public const float LineHeightEm = Face.NotoSansArabic.LineHeightEm;
    }

    /// <summary>Alias of <see cref="Face.NotoSansEthiopic"/>.</summary>
    public static class Ethiopic {
        public const float SizeEm = Face.NotoSansEthiopic.SizeEm;
        public const float TrackingEm = Face.NotoSansEthiopic.TrackingEm;
        public const float LineHeightEm = Face.NotoSansEthiopic.LineHeightEm;
    }
}

public enum UiScript {
    Latin,
    Cyrillic,
    Cjk,
    Japanese,
    Hangul,
    Arabic,
    Ethiopic,
    Extended,
    Emoji,
    Symbols
}

/// <summary>Resolved size / tracking / leading. Tune <see cref="UiType.Face"/> or <see cref="UiType.Locale"/>.</summary>
public readonly record struct UiTypeTune(float SizeEm, float TrackingEm, float LineHeightEm);
