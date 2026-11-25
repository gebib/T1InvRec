using T1InvRec.Data.Debug;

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
        SimPerfCutCommands.Register(registry);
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
        GiveFundDebugCommands.Register(registry);
        DisableCooldownDebugCommands.Register(registry);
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
    public const string TimeOfDayUsage = "time_of_day [HH | HH:MM | isEnabled]";

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "game_speed",
            "game_speed <intSpeed>",
            "Sets match sim speed (-10..20, 1 = normal). Does not change the clock.",
            "Time",
            SetGameSpeed,
            "speed");
        registry.Register(
            "day_night_speed",
            "day_night_speed <intSpeed>",
            "Sets how fast the clock and lighting run together (-10..20, 1 = normal). No effect while time_of_day is frozen.",
            "Time",
            SetDayNightSpeed);
        registry.Register(
            "time_of_day",
            TimeOfDayUsage,
            "Clock and lighting. 12 or 12:00 jumps there and freezes both — the clock stops counting and lighting stays at that hour. true freezes at this moment. false resumes the day/night cycle from here. Remembered across matches until false. Does not pause units; use freeze_the_game for that.",
            "Time",
            SetTimeOfDay);
        registry.Register(
            "freeze_the_game",
            "freeze_the_game [isEnabled]",
            "Holds sim, clock, and day/night at this frame. false resumes from here. Remembered across matches.",
            "Time",
            FreezeTheGame);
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

    private static void SetTimeOfDay(DebugCommandContext ctx) {
        if (!ctx.RequireMatch("time_of_day")) {
            return;
        }

        if (ctx.Args.Count == 0) {
            ctx.Print(TimeOfDayLine(ctx.Runtime));
            return;
        }

        // true/false/on/off only — not 0/1, those are hours (midnight / 01:00).
        var hold = DebugLineParser.ParseOnOff(ctx.Args[0]);
        if (hold is { } freeze) {
            ctx.Runtime.FreezeDay = freeze;
            ctx.Print(TimeOfDayLine(ctx.Runtime));
            return;
        }

        if (!DebugDayClock.TryParse(ctx.Args[0], out var time)) {
            ctx.PrintError("usage: " + TimeOfDayUsage);
            return;
        }

        ctx.Runtime.JumpTimeOfDay = time;
        ctx.Runtime.TimeOfDay = time;
        ctx.Runtime.FreezeDay = true;
        ctx.Print(TimeOfDayLine(ctx.Runtime));
    }

    private static string TimeOfDayLine(DebugRuntimeState runtime) {
        var clock = DebugDayClock.Format(runtime.TimeOfDay);
        return runtime.FreezeDay
            ? "time_of_day: " + clock + "  frozen"
            : "time_of_day: " + clock + "  running";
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
        registry.Register(
            "ai_can_bookmark",
            "ai_can_bookmark [isEnabled]",
            "Studio test: AI plants tactical marks near the human HQ (including under fog). Off by default.",
            "AI",
            SetAiCanBookmark);
    }

    private static void SetAiCanBookmark(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("ai_can_bookmark: " + CoreDebugCommands.Flag(ctx.Runtime.AiCanBookmark));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: ai_can_bookmark [isEnabled]");
            return;
        }

        ctx.Runtime.AiCanBookmark = parsed.Value;
        ctx.Print("ai_can_bookmark: " + CoreDebugCommands.Flag(parsed.Value));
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
        registry.Register("debug_hud", "debug_hud [isEnabled]", "Shows or hides the live telemetry overlay from boot (FPS, sim, memory).", "Render", ShowDebugInfo, "show_debug_info");
        registry.Register(
            "t1_profiler",
            "t1_profiler [isEnabled]",
            "Shows the live hierarchical Performance Analytics Dashboard on the running game. Off = zero-cost scopes.",
            "Render",
            T1Profiler,
            "hp_debug");
        registry.Register(
            "show_outer_edge",
            "show_outer_edge [isEnabled]",
            "When true, pan to the outer red map edge and show red/blue bounds. Off = minimap and scroll stay inside the blue limit.",
            "Render",
            ShowOuterEdge);
        registry.Register(
            DebugWindowSize.Command,
            DebugWindowSize.Usage,
            "Sets the OS game window size: hd (1920x1080), 2k (2560x1440), or WIDTHxHEIGHT. Applies now and is the next-launch default. Does not remember drag-resize.",
            "Render",
            SetDefaultWindowSize);
        registry.Register(
            DebugFrameCap.Command,
            DebugFrameCap.Usage,
            "Studio-only FPS cap: 30, 60, 120, 144, or 0/unlimited. Players only get V-Sync in Options.",
            "Render",
            SetFrameCap);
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

    private static void T1Profiler(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("t1_profiler: " + CoreDebugCommands.Flag(RtsProfiler.IsTrackingActive));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: t1_profiler [isEnabled]");
            return;
        }

        RtsProfiler.HandleDebugCommand(parsed.Value ? RtsProfiler.EnableArgs : RtsProfiler.DisableArgs);
        ctx.Print("t1_profiler: " + CoreDebugCommands.Flag(RtsProfiler.IsTrackingActive));
    }

    private static void ShowOuterEdge(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("show_outer_edge: " + CoreDebugCommands.Flag(ctx.Runtime.PanUnbound));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: show_outer_edge [isEnabled]");
            return;
        }

        ctx.Runtime.PanUnbound = parsed.Value;
        ctx.Print("show_outer_edge: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void SetDefaultWindowSize(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print(WindowSizeStatus(ctx.Runtime));
            return;
        }

        if (!DebugWindowSize.TryParse(ctx.Args, out var width, out var height)) {
            ctx.PrintError("usage: " + DebugWindowSize.UsageHint);
            return;
        }

        ctx.Runtime.ApplyDefaultWindowSize?.Invoke(width, height);
        if (ctx.Runtime.ApplyDefaultWindowSize is null) {
            ctx.Runtime.GameWindowW = width;
            ctx.Runtime.GameWindowH = height;
            ctx.Runtime.GameWindowMaximized = false;
        }

        ctx.Print(WindowSizeStatus(ctx.Runtime));
    }

    private static void SetFrameCap(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print(DebugFrameCap.Command + ": " + DebugFrameCap.Format(ctx.Runtime.FrameCap));
            return;
        }

        if (!DebugFrameCap.TryParse(ctx.Args[0], out var fps)) {
            ctx.PrintError("usage: " + DebugFrameCap.Usage + "   (0 | 30 | 60 | 120 | 144 | unlimited)");
            return;
        }

        ctx.Runtime.FrameCap = fps;
        ctx.Runtime.ApplyStudioVideo?.Invoke();
        ctx.Print(DebugFrameCap.Command + ": " + DebugFrameCap.Format(fps));
    }

    private static string WindowSizeStatus(DebugRuntimeState runtime) {
        return DebugWindowSize.Command + ": " + DebugWindowSize.Label(runtime.GameWindowW, runtime.GameWindowH);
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
