namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Match cheat: fill every resource stock for the local player, or for every AI in the match.
/// </summary>
public static class GiveFundDebugCommands {
    public const string Usage = "give_fund [toAi=false]";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "give_fund",
            Usage,
            "Gives unlimited credits, ore, oil, water, specimens, and geo so any faction can spend. toAi true fills every AI instead.",
            "God",
            GiveFund);
    }

    private static void GiveFund(DebugCommandContext ctx) {
        if (!ctx.RequireMatch("give_fund")) {
            return;
        }

        var toAi = false;
        if (ctx.Args.Count > 1) {
            ctx.PrintError("usage: " + Usage);
            return;
        }

        if (ctx.Args.Count == 1) {
            var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
            if (parsed is null) {
                ctx.PrintError("usage: " + Usage);
                return;
            }

            toAi = parsed.Value;
        }

        if (ctx.Runtime.GiveFund is null) {
            ctx.PrintError("give_fund: not wired");
            return;
        }

        ctx.Print(ctx.Runtime.GiveFund(toAi));
    }
}
