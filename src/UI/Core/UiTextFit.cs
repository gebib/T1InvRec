namespace T1InvRec.UI.Core;

/// <summary>
///     Pixel-width clip with two dots (not three) when a name will not fit.
/// </summary>
public static class UiTextFit {
    public const string Dots = "..";

    public static string Clip(string text, float maxWidth, Func<string, float> width) {
        text ??= "";
        if (maxWidth <= 0f) {
            return "";
        }

        if (width(text) <= maxWidth) {
            return text;
        }

        var dotsW = width(Dots);
        if (dotsW >= maxWidth) {
            return Dots;
        }

        var n = text.Length;
        while (n > 0 && width(text[..n]) + dotsW > maxWidth) {
            n--;
        }

        n = LimitUtf16(n, text);
        return n == 0 ? Dots : text[..n] + Dots;
    }

    /// <summary>
    ///     Word wrap. Overlong tokens split; a wrapping space is consumed, not drawn.
    ///     Uses binary search per line so long pastes stay linear in the number of measures.
    /// </summary>
    public static List<(int Start, int Length)> WrapSpans(string text, float maxWidth, Func<string, float> width) {
        text ??= "";
        var spans = new List<(int Start, int Length)>();
        if (maxWidth <= 0f || text.Length == 0) {
            spans.Add((0, text.Length));
            return spans;
        }

        var lineStart = 0;
        while (lineStart < text.Length) {
            if (text[lineStart] == '\n') {
                spans.Add((lineStart, 0));
                lineStart++;
                continue;
            }

            var newline = text.IndexOf('\n', lineStart);
            var limit = newline < 0 ? text.Length : newline;
            var end = FitEnd(text, lineStart, limit, maxWidth, width);
            if (end < limit) {
                var space = LastSpace(text, lineStart, end);
                if (space >= lineStart) {
                    spans.Add((lineStart, space - lineStart));
                    lineStart = space + 1;
                    continue;
                }

                spans.Add((lineStart, end - lineStart));
                lineStart = end;
                while (lineStart < text.Length && text[lineStart] == ' ') {
                    lineStart++;
                }

                continue;
            }

            spans.Add((lineStart, limit - lineStart));
            lineStart = newline == limit ? limit + 1 : limit;
        }

        if (spans.Count == 0) {
            spans.Add((0, 0));
        }

        return spans;
    }

    private static int FitEnd(string text, int start, int limit, float maxWidth, Func<string, float> width) {
        if (start >= limit) {
            return start;
        }

        if (width(text[start..limit]) <= maxWidth) {
            return limit;
        }

        var lo = start;
        var hi = limit;
        while (true) {
            var mid = AlignDown(text, lo + (hi - lo) / 2);
            if (mid <= lo) {
                mid = Advance(text, lo);
            }

            if (mid >= hi) {
                break;
            }

            if (width(text[start..mid]) <= maxWidth) {
                lo = mid;
            } else {
                hi = mid;
            }
        }

        return lo == start ? Math.Min(Advance(text, start), limit) : lo;
    }

    private static int LastSpace(string text, int start, int end) {
        for (var i = end - 1; i >= start; i--) {
            if (text[i] == ' ') {
                return i;
            }
        }

        return -1;
    }

    private static int AlignDown(string text, int index) {
        if (index > 0 && index < text.Length && char.IsLowSurrogate(text[index]) && char.IsHighSurrogate(text[index - 1])) {
            return index - 1;
        }

        return index;
    }

    /// <summary>Next UTF-16 index, keeping surrogate pairs together.</summary>
    public static int Advance(string text, int index) {
        if ((uint)index >= (uint)text.Length) {
            return text.Length;
        }

        return index + 1 < text.Length && char.IsHighSurrogate(text[index]) && char.IsLowSurrogate(text[index + 1])
            ? index + 2
            : index + 1;
    }

    public static int LimitUtf16(int length, string text) {
        if (length <= 0) {
            return 0;
        }

        if (length > text.Length) {
            return text.Length;
        }

        if (length > 0 && char.IsHighSurrogate(text[length - 1])) {
            return length - 1;
        }

        return length;
    }

    public static List<string> Wrap(string text, float maxWidth, Func<string, float> width) {
        return WrapSpans(text, maxWidth, width)
            .ConvertAll(span => text.Substring(span.Start, span.Length));
    }
}
