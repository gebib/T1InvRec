namespace T1InvRec.Data.Debug;

/// <summary>
///     Splits a terminal line into command + args. Supports "double" and 'single' quotes.
/// </summary>
public static class DebugLineParser {
    public static IReadOnlyList<string> Tokenize(string line) {
        return TokenSpans(line).ConvertAll(span => span.Text);
    }

    public readonly record struct TokenSpan(int Start, int Length, string Text);

    public static List<TokenSpan> TokenSpans(string line) {
        var tokens = new List<TokenSpan>();
        if (string.IsNullOrWhiteSpace(line)) {
            return tokens;
        }

        var i = 0;
        while (i < line.Length) {
            while (i < line.Length && char.IsWhiteSpace(line[i])) {
                i++;
            }

            if (i >= line.Length) {
                break;
            }

            if (line[i] is '"' or '\'') {
                var quote = line[i];
                var tokenStart = i;
                i++;
                var inner = i;
                while (i < line.Length && line[i] != quote) {
                    i++;
                }

                var text = line[inner..i];
                if (i < line.Length) {
                    i++;
                }

                tokens.Add(new TokenSpan(tokenStart, i - tokenStart, text));
                continue;
            }

            var begin = i;
            while (i < line.Length && !char.IsWhiteSpace(line[i])) {
                i++;
            }

            tokens.Add(new TokenSpan(begin, i - begin, line[begin..i]));
        }

        return tokens;
    }

    /// <summary>
    ///     Token under the caret. After a trailing space this is an empty new argument.
    /// </summary>
    public static bool TryTokenAtCaret(string line, int caret, out int start, out int length, out int index) {
        caret = Math.Clamp(caret, 0, line.Length);
        var spans = TokenSpans(line);
        for (var i = 0; i < spans.Count; i++) {
            var span = spans[i];
            var end = span.Start + span.Length;
            var next = i + 1 < spans.Count ? spans[i + 1].Start : line.Length;
            if (caret >= span.Start && caret <= end) {
                start = span.Start;
                length = span.Length;
                index = i;
                return true;
            }

            if (caret > end && caret <= next) {
                start = caret;
                length = 0;
                index = i + 1;
                return true;
            }
        }

        start = caret;
        length = 0;
        index = spans.Count;
        return line.Length > 0 || caret == 0;
    }

    public static bool? ParseToggle(string? value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return null;
        }

        if (value.Equals("on", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)
            || value.Equals("1", StringComparison.OrdinalIgnoreCase)) {
            return true;
        }

        if (value.Equals("off", StringComparison.OrdinalIgnoreCase)
            || value.Equals("false", StringComparison.OrdinalIgnoreCase)
            || value.Equals("0", StringComparison.OrdinalIgnoreCase)) {
            return false;
        }

        return null;
    }

    /// <summary>On/off without 0/1, so a lone <c>0</c> can mean difficulty.</summary>
    public static bool? ParseOnOff(string? value) {
        if (string.IsNullOrWhiteSpace(value)) {
            return null;
        }

        if (value.Equals("on", StringComparison.OrdinalIgnoreCase)
            || value.Equals("true", StringComparison.OrdinalIgnoreCase)) {
            return true;
        }

        if (value.Equals("off", StringComparison.OrdinalIgnoreCase)
            || value.Equals("false", StringComparison.OrdinalIgnoreCase)) {
            return false;
        }

        return null;
    }
}
