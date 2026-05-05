namespace T1InvRec.Data.Debug;

/// <summary>
///     Splits a terminal line into command + args. Supports "double" and 'single' quotes.
/// </summary>
public static class DebugLineParser {
    public static IReadOnlyList<string> Tokenize(string line) {
        var tokens = new List<string>();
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
                i++;
                var start = i;
                while (i < line.Length && line[i] != quote) {
                    i++;
                }

                tokens.Add(line[start..i]);
                if (i < line.Length) {
                    i++;
                }

                continue;
            }

            var begin = i;
            while (i < line.Length && !char.IsWhiteSpace(line[i])) {
                i++;
            }

            tokens.Add(line[begin..i]);
        }

        return tokens;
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
