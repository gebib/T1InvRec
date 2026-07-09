namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Always-available builtins from PT-04. Registered as commands, not a switch in Game1.
/// </summary>
public static class CoreDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.RegisterPlayer("help", "help", "Lists every command with usage and what it does.", "Core", Help);
        registry.RegisterPlayer("clear", "clear", "Clears the terminal scrollback.", "Core", ctx => ctx.Session.Clear());
        registry.RegisterPlayer("quit", "quit | exit", "Closes the terminal, not the game.", "Core", ctx => {
            ctx.Runtime.CloseOverlayRequested = true;
            ctx.Print("closing terminal");
        }, "exit");
        registry.RegisterPlayer("version", "version", "Prints the client version.", "Core", ctx => ctx.Print(ctx.Runtime.Version));
        registry.Register("data_hash", "data_hash", "Prints data-pack and simulation content hashes.", "Core", ctx => {
            ctx.Print("data_hash=" + (string.IsNullOrEmpty(ctx.Runtime.DataHash) ? "(unavailable)" : ctx.Runtime.DataHash));
            ctx.Print("simulation_hash=" + (string.IsNullOrEmpty(ctx.Runtime.SimulationHash) ? "(unavailable)" : ctx.Runtime.SimulationHash));
        }, "datahash");
        registry.Register("unlock_campaigns", "unlock_campaigns [isEnabled]", "Unlocks all campaigns, ignoring emblem locks.", "Core", UnlockCampaigns, "unlock_cam", "unlock-campaigns");
        registry.RegisterPlayer("credits", "credits", "Opens the credits screen.", "Core", Credits);
        MenuDebugCommands.Register(registry);
        TerminalDebugCommands.Register(registry);
        DebugPlayCommands.Register(registry);
        DebugSpawnCommands.Register(registry);
    }

    private static void Help(DebugCommandContext ctx) {
        ctx.PrintBanner("Registered commands:");
        PrintLane(ctx, DebugCommandLanes.Player, DebugCommandLanes.PlayerBlurb, DebugCommandAudience.Player);
        PrintLane(ctx, DebugCommandLanes.Developer, DebugCommandLanes.DeveloperBlurb, DebugCommandAudience.Developer);
    }

    private static void PrintLane(DebugCommandContext ctx, string title, string blurb, DebugCommandAudience audience) {
        var commands = ctx.Registry.Commands.Where(c => c.Audience == audience).ToList();
        if (commands.Count == 0) {
            return;
        }

        ctx.PrintGroup("  [" + title + "]");
        ctx.Print("           " + blurb);
        foreach (var group in commands.GroupBy(c => c.Group).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)) {
            ctx.PrintGroup("    [" + group.Key + "]");
            foreach (var command in group.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)) {
                ctx.PrintCommand("      " + command.Name, command.Usage);
                if (!string.IsNullOrWhiteSpace(command.Summary)) {
                    ctx.Print("             " + command.Summary);
                }
            }
        }
    }

    private static void UnlockCampaigns(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("unlock_campaigns: " + Flag(ctx.Runtime.UnlockCampaigns));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: unlock_campaigns [isEnabled]");
            return;
        }

        ctx.Runtime.UnlockCampaigns = parsed.Value;
        ctx.Runtime.PersistUnlockCampaigns?.Invoke(parsed.Value);
        ctx.Print("unlock_campaigns: " + Flag(parsed.Value));
    }

    private static void Credits(DebugCommandContext ctx) {
        ctx.Runtime.OpenCreditsRequested = true;
        ctx.Print("opening credits");
    }

    internal static string Flag(bool value) {
        return value ? "true" : "false";
    }
}
