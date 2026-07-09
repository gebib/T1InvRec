namespace T1InvRec.Data.Debug;

/// <summary>
///     One positional argument from a command usage string.
///     Write usages as <c>cmd &lt;required&gt; [optional]</c>.
///     Tab fills camelCase names (including single-parameter commands), and leftover names bind to defaults.
/// </summary>
public readonly record struct DebugCommandParam(string Name, bool Required, string? Default = null) {
    public const int TemplateMinCount = 1;

    public bool IsPlaceholder(string token) {
        return !string.IsNullOrEmpty(token)
               && token.Equals(Name, StringComparison.OrdinalIgnoreCase);
    }
}

public static class DebugCommandParams {
    public static bool HasTemplate(IReadOnlyList<DebugCommandParam> parms) {
        return parms.Count >= DebugCommandParam.TemplateMinCount;
    }

    public static IReadOnlyList<DebugCommandParam> FromUsage(string usage) {
        var chunks = UsageChunks(usage);
        if (chunks.Count == 0) {
            return [];
        }

        var start = 0;
        if (chunks[0][0] is not '<' and not '[') {
            start = 1;
        }

        var list = new List<DebugCommandParam>();
        for (var i = start; i < chunks.Count; i++) {
            var chunk = chunks[i];
            if (chunk is "..." or "…" or "|") {
                continue;
            }

            if (TryParseChunk(chunk, out var param)) {
                list.Add(param);
            }
        }

        return list;
    }

    public static bool IsPlaceholder(string token, IReadOnlyList<DebugCommandParam> parms) {
        foreach (var param in parms) {
            if (param.IsPlaceholder(token)) {
                return true;
            }
        }

        return false;
    }

    public static bool TryFind(string token, IReadOnlyList<DebugCommandParam> parms, out DebugCommandParam param) {
        foreach (var item in parms) {
            if (item.IsPlaceholder(token)) {
                param = item;
                return true;
            }
        }

        param = default;
        return false;
    }

    /// <summary>Replaces camelCase placeholders with defaults, or drops them when no default exists.</summary>
    public static IReadOnlyList<string> Bind(IReadOnlyList<string> tokens, IReadOnlyList<DebugCommandParam> parms) {
        if (!HasTemplate(parms) || tokens.Count == 0) {
            return tokens;
        }

        var bound = new List<string> { tokens[0] };
        for (var i = 1; i < tokens.Count; i++) {
            var arg = tokens[i];
            if (!TryFind(arg, parms, out var param)) {
                bound.Add(arg);
                continue;
            }

            if (!string.IsNullOrEmpty(param.Default)) {
                bound.Add(param.Default);
            }
        }

        return bound;
    }

    public static List<(string Text, bool Required, bool Placeholder)> Paint(string line, IReadOnlyList<DebugCommandParam> parms) {
        var painted = new List<(string Text, bool Required, bool Placeholder)>();
        var spans = DebugLineParser.TokenSpans(line);
        var cursor = 0;
        for (var i = 0; i < spans.Count; i++) {
            var span = spans[i];
            if (span.Start > cursor) {
                painted.Add((line[cursor..span.Start], false, false));
            }

            var placeholder = false;
            var required = false;
            if (i > 0 && HasTemplate(parms) && TryFind(span.Text, parms, out var param)) {
                placeholder = true;
                required = param.Required;
            }

            painted.Add((span.Text, required, placeholder));
            cursor = span.Start + span.Length;
        }

        if (cursor < line.Length) {
            painted.Add((line[cursor..], false, false));
        }

        return painted;
    }

    private static bool TryParseChunk(string chunk, out DebugCommandParam param) {
        param = default;
        var required = chunk.StartsWith('<') && chunk.EndsWith('>');
        var optional = chunk.StartsWith('[') && chunk.EndsWith(']');
        var inner = chunk;
        if (required || optional) {
            inner = chunk[1..^1].Trim();
        } else if (!chunk.Contains('|', StringComparison.Ordinal)) {
            return false;
        } else {
            required = true;
        }

        if (inner.Length == 0) {
            return false;
        }

        string? fallback = null;
        var eq = inner.LastIndexOf('=');
        if (eq > 0 && inner.IndexOf('|', StringComparison.Ordinal) < 0 && inner.IndexOf("..", StringComparison.Ordinal) < 0) {
            fallback = inner[(eq + 1)..].Trim();
            inner = inner[..eq].Trim();
        }

        var name = NameFrom(inner);
        if (name.Length == 0) {
            return false;
        }

        fallback ??= InferDefault(name);
        param = new DebugCommandParam(name, required, fallback);
        return true;
    }

    private static string NameFrom(string inner) {
        var tagged = inner.IndexOf('<', StringComparison.Ordinal);
        if (tagged >= 0) {
            var end = inner.IndexOf('>', tagged + 1);
            if (end > tagged + 1) {
                return CanonicalName(ToCamel(inner[(tagged + 1)..end]));
            }
        }

        var first = inner.Split('|')[0].Trim();
        if (IsToggle(first) || IsToggle(inner)) {
            return "isEnabled";
        }

        if (inner.Contains('%', StringComparison.Ordinal) || first.Contains('%', StringComparison.Ordinal)) {
            return "intPercent";
        }

        if (first.Contains("..", StringComparison.Ordinal)) {
            return "intSpeed";
        }

        if (first.StartsWith('#') || first.Contains("rrggbb", StringComparison.OrdinalIgnoreCase)) {
            return "hexColor";
        }

        if (LooksLikeSize(first)) {
            return "size";
        }

        if (LooksLikeLevel(first)) {
            return "intLevel";
        }

        return CanonicalName(ToCamel(first));
    }

    private static string CanonicalName(string name) {
        return name switch {
            "n" or "count" or "amount" => "intNumber",
            "hh" or "hour" => "intHour",
            "enabled" => "isEnabled",
            "level" => "intLevel",
            "speed" => "intSpeed",
            "color" => "hexColor",
            "percent" or "alpha" => "intPercent",
            "id" => "missionId",
            _ => name
        };
    }

    private static string? InferDefault(string name) {
        if (name is "intNumber" or "count" or "amount" or "n") {
            return "1";
        }

        if (name is "resource") {
            return "credits";
        }

        if (name is "slot") {
            return "0";
        }

        if (name is "toAi") {
            return "false";
        }

        return null;
    }

    private static string ToCamel(string raw) {
        var cleaned = new char[raw.Length];
        var n = 0;
        foreach (var ch in raw) {
            if (char.IsLetterOrDigit(ch) || ch is '_' or '-') {
                cleaned[n++] = ch;
            }
        }

        if (n == 0) {
            return "";
        }

        var parts = new string(cleaned, 0, n).Split(['_', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) {
            return "";
        }

        var first = parts[0];
        var camel = char.ToLowerInvariant(first[0]) + (first.Length > 1 ? first[1..] : "");
        for (var i = 1; i < parts.Length; i++) {
            var part = parts[i];
            camel += char.ToUpperInvariant(part[0]) + (part.Length > 1 ? part[1..] : "");
        }

        return camel;
    }

    private static bool IsToggle(string text) {
        return text.Equals("true", StringComparison.OrdinalIgnoreCase)
               || text.Equals("false", StringComparison.OrdinalIgnoreCase)
               || text.Equals("on", StringComparison.OrdinalIgnoreCase)
               || text.Equals("off", StringComparison.OrdinalIgnoreCase)
               || text.Contains("true|false", StringComparison.OrdinalIgnoreCase)
               || text.Contains("on|off", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeLevel(string text) {
        var dash = text.IndexOf('-', StringComparison.Ordinal);
        if (dash <= 0 || dash >= text.Length - 1 || text.Contains("..", StringComparison.Ordinal)) {
            return false;
        }

        return int.TryParse(text[..dash], out _) && int.TryParse(text[(dash + 1)..], out _);
    }

    private static bool LooksLikeSize(string text) {
        var x = text.IndexOf('x', StringComparison.OrdinalIgnoreCase);
        return x > 0 && x < text.Length - 1
                     && int.TryParse(text[..x], out _)
                     && int.TryParse(text[(x + 1)..], out _);
    }

    private static List<string> UsageChunks(string usage) {
        var chunks = new List<string>();
        var i = 0;
        while (i < usage.Length) {
            while (i < usage.Length && char.IsWhiteSpace(usage[i])) {
                i++;
            }

            if (i >= usage.Length) {
                break;
            }

            if (usage[i] is '<' or '[') {
                var open = usage[i];
                var close = open == '<' ? '>' : ']';
                var begin = i;
                i++;
                while (i < usage.Length && usage[i] != close) {
                    i++;
                }

                if (i < usage.Length) {
                    i++;
                }

                chunks.Add(usage[begin..i]);
                continue;
            }

            var start = i;
            while (i < usage.Length && !char.IsWhiteSpace(usage[i]) && usage[i] is not '<' and not '[') {
                i++;
            }

            chunks.Add(usage[start..i]);
        }

        return chunks;
    }
}
