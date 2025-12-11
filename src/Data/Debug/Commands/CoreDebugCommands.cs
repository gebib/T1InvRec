namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Always-available builtins from PT-04. Registered as commands, not a switch in Game1.
/// </summary>
public static class CoreDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("help", "help", "Core", Help);
        registry.Register("clear", "clear", "Core", ctx => ctx.Session.Clear());
        registry.Register("quit", "quit (closes overlay, not the app)", "Core", ctx => {
            ctx.Runtime.CloseOverlayRequested = true;
            ctx.Print("closing overlay");
        });
        registry.Register("version", "version", "Core", ctx => ctx.Print(ctx.Runtime.Version));
        registry.Register("datahash", "datahash", "Core", ctx => {
            ctx.Print("data_hash=" + (string.IsNullOrEmpty(ctx.Runtime.DataHash) ? "(unavailable)" : ctx.Runtime.DataHash));
            ctx.Print("simulation_hash=" + (string.IsNullOrEmpty(ctx.Runtime.SimulationHash) ? "(unavailable)" : ctx.Runtime.SimulationHash));
        });
        registry.Register("unlock-campaigns", "unlock-campaigns [on|off]", "Core", UnlockCampaigns);
    }

    private static void Help(DebugCommandContext ctx) {
        ctx.Print("Registered commands:");
        foreach (var group in ctx.Registry.Commands.GroupBy(c => c.Group).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)) {
            ctx.Print("  [" + group.Key + "]");
            foreach (var command in group.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)) {
                ctx.Print("    " + command.Name.PadRight(20) + command.Usage);
            }
        }
    }

    private static void UnlockCampaigns(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("unlock-campaigns: " + (ctx.Runtime.UnlockCampaigns ? "on" : "off"));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: unlock-campaigns [on|off]");
            return;
        }

        ctx.Runtime.UnlockCampaigns = parsed.Value;
        ctx.Runtime.PersistUnlockCampaigns?.Invoke(parsed.Value);
        ctx.Print("unlock-campaigns: " + (parsed.Value ? "on" : "off"));
    }
}
