namespace T1InvRec.Data.Debug;

public enum DebugResetScope {
    Game,
    Debug,
    Profiler
}

/// <summary>
///     Parses <c>reset [game] [debug] [profiler] [all]</c>. One or more scopes; <c>all</c> is every scope.
/// </summary>
public static class DebugResetScopes {
    public const string Usage = "reset [scopes]";

    public static bool TryParse(IReadOnlyList<string> args, out List<DebugResetScope> scopes, out string error) {
        scopes = [];
        error = "";
        if (args.Count == 0) {
            error = "usage: reset [game] [debug] [profiler] [all]";
            return false;
        }

        var seen = new HashSet<DebugResetScope>();
        foreach (var raw in args) {
            var token = raw.Trim();
            if (token.Equals("all", StringComparison.OrdinalIgnoreCase)) {
                seen.Add(DebugResetScope.Game);
                seen.Add(DebugResetScope.Debug);
                seen.Add(DebugResetScope.Profiler);
                continue;
            }

            if (token.Equals("game", StringComparison.OrdinalIgnoreCase)) {
                seen.Add(DebugResetScope.Game);
                continue;
            }

            if (token.Equals("debug", StringComparison.OrdinalIgnoreCase)) {
                seen.Add(DebugResetScope.Debug);
                continue;
            }

            if (token.Equals("profiler", StringComparison.OrdinalIgnoreCase)
                || token.Equals("studio", StringComparison.OrdinalIgnoreCase)) {
                seen.Add(DebugResetScope.Profiler);
                continue;
            }

            error = "unknown reset scope: " + token + "   usage: reset [game] [debug] [profiler] [all]";
            return false;
        }

        scopes = seen.OrderBy(s => (int)s).ToList();
        return true;
    }

    public static string Format(IReadOnlyList<DebugResetScope> scopes) {
        return string.Join(' ', scopes.Select(s => s.ToString().ToLowerInvariant()));
    }
}
