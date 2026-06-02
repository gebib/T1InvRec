namespace T1InvRec.Data.Debug;

/// <summary>
///     Ranks a typed token against command names. Prefix still wins; otherwise word-segment,
///     substring, then in-order subsequence so <c>grid</c> can suggest <c>tile_grid</c>.
/// </summary>
public static class DebugCommandMatch {
    public const int KindPrefix = 0;
    public const int KindWord = 1;
    public const int KindSubstring = 2;
    public const int KindSubsequence = 3;
    public const int NoMatch = int.MaxValue;

    public static bool TryScore(string query, string candidate, out int kind, out int index) {
        kind = NoMatch;
        index = 0;
        if (string.IsNullOrEmpty(query) || string.IsNullOrEmpty(candidate)) {
            return false;
        }

        if (candidate.StartsWith(query, StringComparison.OrdinalIgnoreCase)) {
            kind = KindPrefix;
            index = 0;
            return true;
        }

        if (query.Length < 2) {
            return false;
        }

        var word = WordStartIndex(query, candidate);
        if (word >= 0) {
            kind = KindWord;
            index = word;
            return true;
        }

        var found = candidate.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (found >= 0) {
            kind = KindSubstring;
            index = found;
            return true;
        }

        if (query.Length < 3) {
            return false;
        }

        if (IsSubsequence(query, candidate, out var first)) {
            kind = KindSubsequence;
            index = first;
            return true;
        }

        return false;
    }

    private static int WordStartIndex(string query, string candidate) {
        var start = 0;
        for (var i = 0; i <= candidate.Length; i++) {
            var boundary = i == candidate.Length
                || candidate[i] is '_' or '-'
                || (i > 0 && char.IsLower(candidate[i - 1]) && char.IsUpper(candidate[i]));
            if (!boundary) {
                continue;
            }

            if (i > start) {
                var slice = candidate[start..i];
                if (slice.StartsWith(query, StringComparison.OrdinalIgnoreCase)) {
                    return start;
                }
            }

            start = i + 1;
        }

        return -1;
    }

    private static bool IsSubsequence(string query, string candidate, out int first) {
        first = 0;
        var qi = 0;
        for (var i = 0; i < candidate.Length && qi < query.Length; i++) {
            if (!CharsEqual(query[qi], candidate[i])) {
                continue;
            }

            if (qi == 0) {
                first = i;
            }

            qi++;
        }

        return qi == query.Length;
    }

    private static bool CharsEqual(char a, char b) {
        return char.ToLowerInvariant(a) == char.ToLowerInvariant(b);
    }
}
