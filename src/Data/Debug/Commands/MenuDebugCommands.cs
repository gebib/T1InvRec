namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Menu / campaign helpers used while Prototype 1 screens are wired.
/// </summary>
public static class MenuDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("unlock_sr", "unlock_sr [true|false]", "Unlocks speedrun in the menus.", "Menu", UnlockSpeedrun, "unlock_speedrun", "unlock-speedrun");
        registry.Register("complete_m", "complete_m <id>", "Marks a mission id complete in campaign progress.", "Menu", CompleteMission, "complete_mission", "complete-mission");
        registry.Register("reset_prog", "reset_prog", "Clears campaign progress (keeps unlock-all).", "Menu", ResetProgress, "reset_progress", "reset-progress");
        registry.Register("mp_first", "mp_first [true|false]", "Sets the first-time multiplayer flag.", "Menu", MpFirstTime, "mp_first_time", "mp-first-time");
        registry.Register("set_rank", "set_rank <name|0-11>", "Sets player rank by name or 0-11.", "Menu", SetRank, "set-rank");
        registry.Register("hide_svc", "hide_svc [true|false]", "Hides or shows the menu service-status line.", "Menu", HideServiceStatus, "hide_service_status");
        registry.Register("show_mk", "show_mk [true|false]", "Shows or hides menu keybind hints.", "Menu", ShowMenuKeys, "show_menu_keys", "show-menu-keys");
        registry.Register("goto", "goto <screen>", "Opens a named menu screen.", "Menu", Goto);
    }

    private static void UnlockSpeedrun(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("unlock_sr: " + CoreDebugCommands.Flag(ctx.Runtime.UnlockSpeedrun));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: unlock_sr [true|false]");
            return;
        }

        ctx.Runtime.UnlockSpeedrun = parsed.Value;
        ctx.Runtime.PersistUnlockSpeedrun?.Invoke(parsed.Value);
        ctx.Print("unlock_sr: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void CompleteMission(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.PrintError("usage: complete_m <id>");
            return;
        }

        var id = ctx.Args[0];
        ctx.Runtime.CompleteMission?.Invoke(id);
        ctx.Print("complete_m: " + id);
    }

    private static void ResetProgress(DebugCommandContext ctx) {
        ctx.Runtime.ResetProgress?.Invoke();
        ctx.Print("progress reset");
    }

    private static void MpFirstTime(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.PrintError("usage: mp_first [true|false]");
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: mp_first [true|false]");
            return;
        }

        ctx.Runtime.PersistMpFirstTime?.Invoke(parsed.Value);
        ctx.Print("mp_first: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void SetRank(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.PrintError("usage: set_rank <name|0-11>");
            return;
        }

        var name = string.Join(' ', ctx.Args);
        ctx.Runtime.SetRank?.Invoke(name);
        ctx.Print("set_rank: " + name);
    }

    private static void HideServiceStatus(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.PrintError("usage: hide_svc [true|false]");
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: hide_svc [true|false]");
            return;
        }

        ctx.Runtime.PersistHideServiceStatus?.Invoke(parsed.Value);
        ctx.Print("hide_svc: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void ShowMenuKeys(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("show_mk: " + CoreDebugCommands.Flag(ctx.Runtime.ShowMenuKeys));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: show_mk [true|false]");
            return;
        }

        ctx.Runtime.ShowMenuKeys = parsed.Value;
        ctx.Runtime.PersistShowMenuKeys?.Invoke(parsed.Value);
        ctx.Print("show_mk: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void Goto(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.PrintError("usage: goto <screen>");
            return;
        }

        ctx.Runtime.GotoScreenRequested = ctx.Args[0];
        ctx.Print("goto: " + ctx.Args[0]);
    }
}
