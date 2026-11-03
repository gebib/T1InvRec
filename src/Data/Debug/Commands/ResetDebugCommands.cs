namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Deletes locally saved game / debug / profiler values. Host wires file deletes.
/// </summary>
public static class ResetDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "reset",
            DebugResetScopes.Usage,
            "Deletes locally saved values for Game, Debug, and/or Profiler. Accepts one or more of: game, debug, profiler, all.",
            "Studio",
            Reset);
    }

    private static void Reset(DebugCommandContext ctx) {
        if (!DebugResetScopes.TryParse(ctx.Args, out var scopes, out var error)) {
            ctx.PrintError(error);
            return;
        }

        foreach (var scope in scopes) {
            ApplyInMemory(ctx, scope);
        }

        ctx.Runtime.ResetLocal?.Invoke(scopes);
        ctx.Print("reset: " + DebugResetScopes.Format(scopes));
    }

    private static void ApplyInMemory(DebugCommandContext ctx, DebugResetScope scope) {
        switch (scope) {
            case DebugResetScope.Debug:
                ctx.Session.Clear();
                ctx.Session.History.Clear();
                break;
            case DebugResetScope.Profiler:
                ctx.Runtime.HasStudioWindow = false;
                ctx.Runtime.StudioX = 0;
                ctx.Runtime.StudioY = 0;
                ctx.Runtime.StudioW = 0;
                ctx.Runtime.StudioH = 0;
                ctx.Runtime.ShowHpDebug = false;
                ctx.Runtime.RequestStudioRecenter = true;
                break;
        }
    }
}
