using System.Buffers;
using System.Text;
using T1InvRec.Data.Text;

namespace T1InvRec.UI.Core;

/// <summary>One shaped slice of a label: same script, same raster size.</summary>
public readonly record struct UiPaintRun(string Text, UiScript Script);

/// <summary>
///     Splits player-typed strings so emoji / symbols can use their own optical size
///     without stretching Orbitron on the same line.
/// </summary>
public static class UiPaintRuns {
    public static IReadOnlyList<UiPaintRun> Of(string? text) {
        if (string.IsNullOrEmpty(text)) {
            return [];
        }

        var runs = new List<UiPaintRun>();
        var i = 0;
        var start = 0;
        var script = OfGrapheme(text, 0);
        i = Utf8Text.Advance(text, 0);
        while (i < text.Length) {
            var next = Utf8Text.Advance(text, i);
            var nextScript = OfGrapheme(text, i);
            if (nextScript != script) {
                runs.Add(new UiPaintRun(text[start..i], script));
                start = i;
                script = nextScript;
            }

            i = next;
        }

        runs.Add(new UiPaintRun(text[start..], script));
        return runs;
    }

    public static UiScript OfGrapheme(string text, int index) {
        var end = Utf8Text.Advance(text, index);
        if (end <= index) {
            return UiScript.Latin;
        }

        var emoji = false;
        var symbols = false;
        var i = index;
        while (i < end) {
            if (Rune.DecodeFromUtf16(text.AsSpan(i), out var rune, out var used) != System.Buffers.OperationStatus.Done) {
                break;
            }

            var v = rune.Value;
            if (IsEmoji(v)) {
                emoji = true;
            } else if (IsSymbol(v)) {
                symbols = true;
            }

            i += Math.Max(1, used);
        }

        if (emoji) {
            return UiScript.Emoji;
        }

        if (symbols) {
            return UiScript.Symbols;
        }

        return UiTypeface.ScriptOf(text[index..end]);
    }

    public static bool IsEmoji(int value) {
        return value is 0x200D or 0xFE0F or 0x20E3
            or (>= 0x1F1E6 and <= 0x1F1FF)
            or (>= 0x1F000 and <= 0x1FAFF)
            or (>= 0x1F300 and <= 0x1F9FF)
            or (>= 0x2600 and <= 0x27BF)
            or (>= 0xFE00 and <= 0xFE0F)
            or (>= 0xE0020 and <= 0xE007F);
    }

    public static bool IsSymbol(int value) {
        if (IsEmoji(value)) {
            return false;
        }

        return value is (>= 0x2190 and <= 0x21FF)
            or (>= 0x2200 and <= 0x22FF)
            or (>= 0x2300 and <= 0x23FF)
            or (>= 0x2460 and <= 0x24FF)
            or (>= 0x2500 and <= 0x25FF)
            or (>= 0x2B00 and <= 0x2BFF);
    }
}
