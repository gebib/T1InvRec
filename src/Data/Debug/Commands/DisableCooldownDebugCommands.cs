namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Developer cheat: skip recharge waits on superweapons and any other weapon cooldown.
/// </summary>
public static class DisableCooldownDebugCommands {
    public const string Usage = "disable_cooldown [isEnabled]";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "disable_cooldown",
            Usage,
            "When true, weapons and superweapons skip cooldown and stay ready. Developer/testing only.",
            "God",
            SetDisableCooldown);
    }

    private static void SetDisableCooldown(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("disable_cooldown: " + CoreDebugCommands.Flag(ctx.Runtime.DisableCooldown));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: " + Usage);
            return;
        }

        ctx.Runtime.DisableCooldown = parsed.Value;
        ctx.Print("disable_cooldown: " + CoreDebugCommands.Flag(parsed.Value));
    }
}
