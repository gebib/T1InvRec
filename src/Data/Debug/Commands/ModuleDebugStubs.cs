namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Table commands registered now so <c>help</c> lists them. Real systems overwrite these later.
/// </summary>
public static class ModuleDebugStubs {
    public static void Register(DebugCommandRegistry registry) {
        GodDebugCommands.Register(registry);
        FogDebugCommands.Register(registry);
        OutcomeDebugCommands.Register(registry);
        TimeDebugCommands.Register(registry);
        AiDebugCommands.Register(registry);
        NetDebugCommands.Register(registry);
        SaveDebugCommands.Register(registry);
        RenderDebugCommands.Register(registry);
        AudioDebugCommands.Register(registry);
    }
}

public static class GodDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("god", "god [isEnabled]", "Makes local units invincible. Not implemented yet.", "God", ctx => Stub(ctx, "god"));
        registry.Register("give", "give <resource> <intNumber>", "Adds n of a resource to the local player. Not implemented yet.", "God", ctx => Stub(ctx, "give"));
        registry.Register("spawn", "spawn <defId> [intNumber]", "Spawns defId units. Not implemented yet.", "God", ctx => Stub(ctx, "spawn"));
    }

    private static void Stub(DebugCommandContext ctx, string name) {
        if (!ctx.RequireMatch(name)) {
            return;
        }

        ctx.NotImplementedYet(name);
    }
}

public static class FogDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("fog", "fog [isEnabled]", "Turns fog of war on or off.", "Fog", SetFog, "set_fog");
    }

    private static void SetFog(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("fog: " + CoreDebugCommands.Flag(ctx.Runtime.FogOfWar));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: fog [isEnabled]");
            return;
        }

        ctx.Runtime.FogOfWar = parsed.Value;
        ctx.Print("fog: " + CoreDebugCommands.Flag(parsed.Value));
    }
}

public static class OutcomeDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("win", "win", "Instantly wins the current match. Not implemented yet.", "Outcome", ctx => Stub(ctx, "win"));
        registry.Register("lose", "lose", "Instantly loses the current match. Not implemented yet.", "Outcome", ctx => Stub(ctx, "lose"));
        registry.Register("end_mission", "end_mission", "Completes the current mission. Not implemented yet.", "Outcome", ctx => Stub(ctx, "end_mission"), "complete-mission", "finish_mission");
    }

    private static void Stub(DebugCommandContext ctx, string name) {
        if (!ctx.RequireMatch(name)) {
            return;
        }

        ctx.NotImplementedYet(name);
    }
}

public static class TimeDebugCommands {
    private const string FreezeTheDayUsage = "usage: freeze_the_day [timeOrEnabled]   (true | false | 0–23 | HH:MM)";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register("game_speed", "game_speed <intSpeed>", "Sets sim speed (-10..20, 1 = normal). Independent of day/night.", "Time", SetGameSpeed, "set_game_speed", "speed");
        registry.Register("day_night_speed", "day_night_speed <intSpeed>", "Sets day/night speed (-10..20). Independent of sim speed.", "Time", SetDayNightSpeed, "set_day_night_cycle_speed");
        registry.Register("pause", "pause [isEnabled]", "Pauses or resumes the match. Not implemented yet.", "Time", ctx => {
            if (!ctx.RequireMatch("pause")) {
                return;
            }

            ctx.NotImplementedYet("pause");
        });
        registry.Register(
            "freeze_the_day",
            "freeze_the_day [timeOrEnabled]",
            "Locks the day/night clock at a time, at now (true), or resumes from here (false).",
            "Time",
            FreezeTheDay,
            "freeze_hour",
            "freeze_time_at",
            "freeze_day");
        registry.Register(
            "freeze_the_game",
            "freeze_the_game [isEnabled]",
            "Freezes all match simulation at this frame. false resumes from the same tick.",
            "Time",
            FreezeTheGame,
            "freeze_game");
    }

    private static void SetGameSpeed(DebugCommandContext ctx) {
        SetScale(ctx, "game_speed", get: () => ctx.Runtime.GameSpeedSetting, set: v => {
            ctx.Runtime.GameSpeedSetting = v;
            ctx.Runtime.SimSpeed = DebugTimeScale.Multiplier(v);
        });
    }

    private static void SetDayNightSpeed(DebugCommandContext ctx) {
        SetScale(ctx, "day_night_speed", get: () => ctx.Runtime.DayNightCycleSpeed, set: v => ctx.Runtime.DayNightCycleSpeed = v);
    }

    private static void SetScale(DebugCommandContext ctx, string name, Func<int> get, Action<int> set) {
        if (!ctx.RequireMatch(name)) {
            return;
        }

        if (ctx.Args.Count == 0) {
            ctx.Print(name + ": " + DebugTimeScale.Format(get()));
            return;
        }

        if (!DebugTimeScale.TryParse(ctx.Args[0], out var setting)) {
            ctx.PrintError("usage: " + name + " <intSpeed>   (-10..20, 1 = normal)");
            return;
        }

        set(setting);
        ctx.Print(name + ": " + DebugTimeScale.Format(setting));
    }

    private static void FreezeTheDay(DebugCommandContext ctx) {
        if (!ctx.RequireMatch("freeze_the_day")) {
            return;
        }

        if (ctx.Args.Count == 0) {
            if (ctx.Runtime.FrozenTimeOfDay is { } locked) {
                ctx.Print("freeze_the_day: " + DebugDayClock.Format(locked) + " (cycle stopped)");
                return;
            }

            ctx.Print("freeze_the_day: false");
            return;
        }

        var token = ctx.Args[0];
        var toggle = DebugLineParser.ParseOnOff(token);
        if (toggle == false) {
            ctx.Runtime.FrozenTimeOfDay = null;
            ctx.Runtime.FreezeDayAtNow = false;
            ctx.Print("freeze_the_day: false (cycle continues)");
            return;
        }

        if (toggle == true) {
            LockDayAtNow(ctx);
            return;
        }

        if (!DebugDayClock.TryParse(token, out var time)) {
            ctx.PrintError(FreezeTheDayUsage);
            return;
        }

        ctx.Runtime.FreezeDayAtNow = false;
        ctx.Runtime.FrozenTimeOfDay = time;
        ctx.Print("freeze_the_day: " + DebugDayClock.Format(time) + " (cycle stopped)");
    }

    private static void LockDayAtNow(DebugCommandContext ctx) {
        if (ctx.Runtime.ReadMatchTimeOfDay is { } read) {
            var now = DebugDayClock.Wrap(read());
            ctx.Runtime.FrozenTimeOfDay = now;
            ctx.Runtime.FreezeDayAtNow = false;
            ctx.Print("freeze_the_day: true " + DebugDayClock.Format(now) + " (cycle stopped)");
            return;
        }

        ctx.Runtime.FreezeDayAtNow = true;
        ctx.Print("freeze_the_day: true (locking current clock)");
    }

    private static void FreezeTheGame(DebugCommandContext ctx) {
        if (!ctx.RequireMatch("freeze_the_game")) {
            return;
        }

        if (ctx.Args.Count == 0) {
            ctx.Print("freeze_the_game: " + CoreDebugCommands.Flag(ctx.Runtime.FreezeGame));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: freeze_the_game [isEnabled]");
            return;
        }

        ctx.Runtime.FreezeGame = parsed.Value;
        ctx.Print("freeze_the_game: " + CoreDebugCommands.Flag(parsed.Value));
    }
}

public static class AiDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("ai", "ai [isEnabled]", "Enables or disables match AI. Not implemented yet.", "AI", ctx => {
            if (!ctx.RequireMatch("ai")) {
                return;
            }

            ctx.NotImplementedYet("ai");
        });
    }
}

public static class NetDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("net", "net <mode>", "Prints net status or lockstep hash. Not implemented yet.", "Net", ctx => ctx.NotImplementedYet("net"));
    }
}

public static class SaveDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("save", "save [slot]", "Writes a save to an optional slot. Not implemented yet.", "Save", ctx => ctx.NotImplementedYet("save"));
        registry.Register("load", "load [slot]", "Loads a save from an optional slot. Not implemented yet.", "Save", ctx => ctx.NotImplementedYet("load"));
    }
}

public static class RenderDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("render", "render <mode>", "Toggles lod/bounds/facings debug. Not implemented yet.", "Render", ctx => ctx.NotImplementedYet("render"));
        registry.Register("tile_grid", "tile_grid [isEnabled]", "Shows or hides the isometric tile grid.", "Render", ActivateTileGrid, "activate_tile_grid");
        registry.Register(
            "collision_box",
            "collision_box [isEnabled]",
            "Shows or hides physics collision: unit circles and building ground footprints.",
            "Render",
            ShowCollisionBox,
            "show_collition_box",
            "show_collision_box");
        registry.Register("debug_hud", "debug_hud [isEnabled]", "Shows or hides the live gameplay debug overlay.", "Render", ShowDebugInfo, "show_debug_info");
        registry.Register("pan_unbound", "pan_unbound [isEnabled]", "Debug: pan to the outer red map edge and show red/blue bounds. Off = minimap and scroll stay inside the blue limit.", "Render", PanUnbound);
    }

    private static void ActivateTileGrid(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("tile_grid: " + CoreDebugCommands.Flag(ctx.Runtime.ShowTileGrid));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: tile_grid [isEnabled]");
            return;
        }

        ctx.Runtime.ShowTileGrid = parsed.Value;
        ctx.Print("tile_grid: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void ShowCollisionBox(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("collision_box: " + CoreDebugCommands.Flag(ctx.Runtime.ShowCollisionBox));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: collision_box [isEnabled]");
            return;
        }

        ctx.Runtime.ShowCollisionBox = parsed.Value;
        ctx.Print("collision_box: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void ShowDebugInfo(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("debug_hud: " + CoreDebugCommands.Flag(ctx.Runtime.ShowDebugInfo));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: debug_hud [isEnabled]");
            return;
        }

        ctx.Runtime.ShowDebugInfo = parsed.Value;
        ctx.Runtime.PersistShowDebugInfo?.Invoke(parsed.Value);
        ctx.Print("debug_hud: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void PanUnbound(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("pan_unbound: " + CoreDebugCommands.Flag(ctx.Runtime.PanUnbound));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: pan_unbound [isEnabled]");
            return;
        }

        ctx.Runtime.PanUnbound = parsed.Value;
        ctx.Print("pan_unbound: " + CoreDebugCommands.Flag(parsed.Value));
    }
}

public static class AudioDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("audio", "audio <mode> [bus]", "Listener viz or mute a bus. Not implemented yet.", "Audio", ctx => ctx.NotImplementedYet("audio"));
        registry.Register("hear_enemy", "hear_enemy [isEnabled]", "Hear enemy base-control VO (training, construction, barks). Off by default.", "Audio", HearEnemyBase, "hear_enemy_base");
    }

    private static void HearEnemyBase(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("hear_enemy: " + CoreDebugCommands.Flag(ctx.Runtime.HearEnemyBaseControl));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: hear_enemy [isEnabled]");
            return;
        }

        ctx.Runtime.HearEnemyBaseControl = parsed.Value;
        ctx.Print("hear_enemy: " + CoreDebugCommands.Flag(parsed.Value));
    }
}
