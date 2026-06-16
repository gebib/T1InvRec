using System.Buffers;
using System.Globalization;
using System.Text;

namespace T1InvRec.Data.Text;

/// <summary>
///     Full Unicode (utf8mb4) helpers for chat, nicknames, and any player-typed string.
///     Length limits are grapheme clusters; UTF-8 I/O never splits a code point.
/// </summary>
public static class Utf8Text {
    public const int ChatMaxGraphemes = 512;
    public const int ChatMaxUtf8Bytes = 2048;
    public const int WireMaxUtf8Bytes = 65535;

    /// <summary>UTF-8 without BOM; invalid bytes become U+FFFD instead of throwing.</summary>
    public static readonly Encoding Utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    public static string Sanitize(string? text, bool keepPendingHighSurrogate = false) {
        if (string.IsNullOrEmpty(text)) {
            return "";
        }

        var pending = keepPendingHighSurrogate
            && text.Length > 0
            && char.IsHighSurrogate(text[^1]);
        var body = pending ? text[..^1] : text;
        if (body.Length == 0) {
            return pending ? text : "";
        }

        var builder = new StringBuilder(body.Length);
        var i = 0;
        while (i < body.Length) {
            if (Rune.DecodeFromUtf16(body.AsSpan(i), out var rune, out var consumed) != OperationStatus.Done) {
                builder.Append(Rune.ReplacementChar);
                i += Math.Max(1, consumed);
                continue;
            }

            builder.Append(rune.ToString());
            i += consumed;
        }

        if (pending) {
            builder.Append(text[^1]);
        }

        return builder.ToString();
    }

    public static int GraphemeCount(string? text) {
        if (string.IsNullOrEmpty(text)) {
            return 0;
        }

        var n = 0;
        var i = 0;
        while (i < text.Length) {
            i = Advance(text, i);
            n++;
        }

        return n;
    }

    public static string ClipGraphemes(string? text, int maxGraphemes) {
        text ??= "";
        if (maxGraphemes <= 0 || text.Length == 0) {
            return "";
        }

        var i = 0;
        var n = 0;
        while (i < text.Length && n < maxGraphemes) {
            i = Advance(text, i);
            n++;
        }

        return i >= text.Length ? text : text[..i];
    }

    public static string ClipUtf8Bytes(string? text, int maxBytes) {
        text ??= "";
        if (maxBytes <= 0 || text.Length == 0) {
            return "";
        }

        var bytes = Utf8.GetByteCount(text);
        if (bytes <= maxBytes) {
            return text;
        }

        var i = 0;
        var used = 0;
        while (i < text.Length) {
            var next = Advance(text, i);
            var extra = Utf8.GetByteCount(text.AsSpan(i, next - i));
            if (used + extra > maxBytes) {
                break;
            }

            used += extra;
            i = next;
        }

        return text[..i];
    }

    public static string ClipChat(string? text) {
        return ClipUtf8Bytes(ClipGraphemes(Sanitize(text), ChatMaxGraphemes), ChatMaxUtf8Bytes);
    }

    /// <summary>Next grapheme boundary (keeps surrogate pairs and ZWJ emoji together).</summary>
    public static int Advance(string text, int index) {
        if ((uint)index >= (uint)text.Length) {
            return text.Length;
        }

        var len = StringInfo.GetNextTextElementLength(text, index);
        return index + Math.Max(1, len);
    }

    public static int Retreat(string text, int index) {
        if (index <= 0 || text.Length == 0) {
            return 0;
        }

        index = Math.Min(index, text.Length);
        var i = 0;
        while (true) {
            var next = Advance(text, i);
            if (next >= index) {
                return i;
            }

            i = next;
        }
    }

    public static int AlignDown(string text, int index) {
        if (index <= 0) {
            return 0;
        }

        if (index >= text.Length) {
            return text.Length;
        }

        var i = 0;
        while (true) {
            var next = Advance(text, i);
            if (next == index) {
                return index;
            }

            if (next > index) {
                return i;
            }

            i = next;
        }
    }

    /// <summary>Grapheme end covering <paramref name="index"/> (partial clusters expand to the right).</summary>
    public static int AlignEnd(string text, int index) {
        if (index <= 0) {
            return 0;
        }

        if (index >= text.Length) {
            return text.Length;
        }

        var down = AlignDown(text, index);
        return down == index ? index : Advance(text, down);
    }

    public static int Utf8ByteCount(string? text) {
        return string.IsNullOrEmpty(text) ? 0 : Utf8.GetByteCount(text);
    }
}
