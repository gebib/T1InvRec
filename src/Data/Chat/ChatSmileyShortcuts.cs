namespace T1InvRec.Data.Chat;

/// <summary>
///     Turns typed emoticons into catalog glyphs. Longest match wins.
///     <c>:name:</c> codes with a name longer than one character stay as text unless Tab accepts a suggestion.
///     <c>http://</c> is not turned into a meh face.
/// </summary>
public static class ChatSmileyShortcuts {
    public readonly record struct Suggestion(int Start, int Length, string Shortcut, string Glyph, string Suffix);

    public static (string Text, int Caret) Apply(string? text, int caret, ChatSmileyCatalog? catalog = null) {
        catalog ??= ChatSmileyCatalog.Current;
        text ??= "";
        if (text.Length == 0 || catalog.Items.Count == 0) {
            return (text, Math.Clamp(caret, 0, text.Length));
        }

        caret = Math.Clamp(caret, 0, text.Length);
        var keys = AutoKeys(catalog);
        var expanded = Expand(text, keys);
        var prefix = Expand(text[..caret], keys);
        return (expanded, Math.Clamp(prefix.Length, 0, expanded.Length));
    }

    public static string Expand(string text, ChatSmileyCatalog? catalog = null) {
        catalog ??= ChatSmileyCatalog.Current;
        return Expand(text ?? "", AutoKeys(catalog));
    }

    /// <summary>
    ///     True for <c>:smile:</c>-style codes whose name is more than one character.
    ///     One-character codes such as <c>:v:</c> still auto-expand.
    /// </summary>
    public static bool IsNamedCode(string? shortcut) {
        if (string.IsNullOrEmpty(shortcut) || shortcut.Length < 4 || shortcut[0] != ':' || shortcut[^1] != ':') {
            return false;
        }

        return NameOf(shortcut).Length > 1;
    }

    public static bool TrySuggest(string? text, int caret, out Suggestion suggestion, ChatSmileyCatalog? catalog = null) {
        suggestion = default;
        catalog ??= ChatSmileyCatalog.Current;
        text ??= "";
        if (text.Length == 0 || catalog.Items.Count == 0) {
            return false;
        }

        caret = Math.Clamp(caret, 0, text.Length);
        if (!TryToken(text, caret, out var start, out var length, out var typedName)) {
            return false;
        }

        if (!TryBestNamed(typedName, catalog, out var shortcut, out var glyph)) {
            return false;
        }

        var token = text.AsSpan(start, length);
        var suffix = shortcut.AsSpan().StartsWith(token, StringComparison.OrdinalIgnoreCase)
            ? shortcut[length..]
            : "";
        suggestion = new Suggestion(start, length, shortcut, glyph, suffix);
        return true;
    }

    public static bool TryAccept(string? text, int caret, out string next, out int nextCaret, ChatSmileyCatalog? catalog = null) {
        next = text ?? "";
        nextCaret = Math.Clamp(caret, 0, next.Length);
        if (!TrySuggest(text, caret, out var hit, catalog)) {
            return false;
        }

        next = next.Remove(hit.Start, hit.Length).Insert(hit.Start, hit.Glyph);
        nextCaret = hit.Start + hit.Glyph.Length;
        return true;
    }

    private static List<(string Shortcut, string Glyph)> AutoKeys(ChatSmileyCatalog catalog) {
        var keys = new List<(string Shortcut, string Glyph)>();
        foreach (var item in catalog.Items) {
            foreach (var shortcut in item.Shortcuts) {
                if (string.IsNullOrEmpty(shortcut) || IsNamedCode(shortcut)) {
                    continue;
                }

                keys.Add((shortcut, item.Glyph));
            }
        }

        keys.Sort((a, b) => b.Shortcut.Length.CompareTo(a.Shortcut.Length));
        return keys;
    }

    private static string Expand(string text, List<(string Shortcut, string Glyph)> keys) {
        if (keys.Count == 0 || text.Length == 0) {
            return text;
        }

        var output = new System.Text.StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length) {
            if (TryMatch(text, i, keys, out var shortcut, out var glyph)) {
                output.Append(glyph);
                i += shortcut.Length;
                continue;
            }

            output.Append(text[i]);
            i++;
        }

        return output.ToString();
    }

    private static bool TryMatch(
        string text,
        int index,
        List<(string Shortcut, string Glyph)> keys,
        out string shortcut,
        out string glyph) {
        foreach (var key in keys) {
            var token = key.Shortcut;
            if (index + token.Length > text.Length) {
                continue;
            }

            if (!text.AsSpan(index, token.Length).Equals(token, StringComparison.Ordinal)) {
                continue;
            }

            if (!CanStart(text, index, token)) {
                continue;
            }

            shortcut = token;
            glyph = key.Glyph;
            return true;
        }

        shortcut = "";
        glyph = "";
        return false;
    }

    private static bool CanStart(string text, int index, string shortcut) {
        if (IsUrlSlash(text, index, shortcut)) {
            return false;
        }

        if (shortcut.Length >= 3 && shortcut[0] == ':' && shortcut[^1] == ':') {
            return index == 0 || char.IsWhiteSpace(text[index - 1]);
        }

        if (shortcut[0] is 'x' or 'X' or 'B' or '8') {
            return index == 0 || !char.IsLetterOrDigit(text[index - 1]);
        }

        return true;
    }

    private static bool IsUrlSlash(string text, int index, string shortcut) {
        if (shortcut is not (":/" or ":-/")) {
            return false;
        }

        if (index > 0 && text[index - 1] == '/') {
            return true;
        }

        var after = index + shortcut.Length;
        return after < text.Length && text[after] == '/';
    }

    private static string NameOf(string shortcut) {
        return shortcut.Length < 2 ? "" : shortcut[1..^1];
    }

    private static bool IsNameChar(char c) {
        return char.IsLetterOrDigit(c) || c is '_' or '+';
    }

    private static bool TryToken(string text, int caret, out int start, out int length, out string typedName) {
        start = 0;
        length = 0;
        typedName = "";
        if (caret <= 0) {
            return false;
        }

        var close = caret > 0 && text[caret - 1] == ':';
        var nameEnd = close ? caret - 1 : caret;
        var i = nameEnd;
        while (i > 0 && IsNameChar(text[i - 1])) {
            i--;
        }

        if (i <= 0 || text[i - 1] != ':') {
            return false;
        }

        start = i - 1;
        if (start > 0 && !char.IsWhiteSpace(text[start - 1])) {
            return false;
        }

        var nameLen = nameEnd - i;
        if (nameLen < 1) {
            return false;
        }

        length = caret - start;
        typedName = text.Substring(i, nameLen);
        return true;
    }

    private static bool TryBestNamed(string typedName, ChatSmileyCatalog catalog, out string shortcut, out string glyph) {
        shortcut = "";
        glyph = "";
        var bestKind = int.MaxValue;
        var bestIndex = int.MaxValue;
        var bestLength = int.MaxValue;
        string? bestShortcut = null;
        string? bestGlyph = null;
        foreach (var item in catalog.Items) {
            foreach (var code in item.Shortcuts) {
                if (!IsNamedCode(code)) {
                    continue;
                }

                var name = NameOf(code);
                if (!TryScore(typedName, name, out var kind, out var index)) {
                    continue;
                }

                var better = kind < bestKind
                    || (kind == bestKind && index < bestIndex)
                    || (kind == bestKind && index == bestIndex && name.Length < bestLength)
                    || (kind == bestKind && index == bestIndex && name.Length == bestLength
                        && string.Compare(code, bestShortcut, StringComparison.OrdinalIgnoreCase) < 0);
                if (!better) {
                    continue;
                }

                bestKind = kind;
                bestIndex = index;
                bestLength = name.Length;
                bestShortcut = code;
                bestGlyph = item.Glyph;
            }
        }

        if (bestShortcut is null || bestGlyph is null) {
            return false;
        }

        shortcut = bestShortcut;
        glyph = bestGlyph;
        return true;
    }

    private static bool TryScore(string query, string name, out int kind, out int index) {
        kind = int.MaxValue;
        index = int.MaxValue;
        if (name.Equals(query, StringComparison.OrdinalIgnoreCase)) {
            kind = 0;
            index = 0;
            return true;
        }

        if (name.StartsWith(query, StringComparison.OrdinalIgnoreCase)) {
            kind = 1;
            index = 0;
            return true;
        }

        if (query.Length < 2) {
            return false;
        }

        var under = name.IndexOf('_');
        while (under >= 0 && under + 1 < name.Length) {
            var rest = name[(under + 1)..];
            if (rest.StartsWith(query, StringComparison.OrdinalIgnoreCase)) {
                kind = 2;
                index = under + 1;
                return true;
            }

            under = name.IndexOf('_', under + 1);
        }

        var found = name.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (found >= 0) {
            kind = 3;
            index = found;
            return true;
        }

        return false;
    }
}
