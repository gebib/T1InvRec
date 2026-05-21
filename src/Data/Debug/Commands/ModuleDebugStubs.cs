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
        registry.Register("god", "god [on|off]", "Makes local units invincible. Not implemented yet.", "God", ctx => Stub(ctx, "god"));
        registry.Register("give", "give <resource> <n>", "Adds n of a resource to the local player. Not implemented yet.", "God", ctx => Stub(ctx, "give"));
        registry.Register("spawn", "spawn <defId> [count]", "Spawns defId units. Not implemented yet.", "God", ctx => Stub(ctx, "spawn"));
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
        registry.Register("set_fog", "set_fog [true|false]", "Turns fog of war on or off.", "Fog", SetFog);
    }

    private static void SetFog(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("set_fog: " + CoreDebugCommands.Flag(ctx.Runtime.FogOfWar));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: set_fog [true|false]");
            return;
        }

        ctx.Runtime.FogOfWar = parsed.Value;
        ctx.Print("set_fog: " + CoreDebugCommands.Flag(parsed.Value));
    }
}

public static class OutcomeDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("win", "win", "Instantly wins the current match. Not implemented yet.", "Outcome", ctx => Stub(ctx, "win"));
        registry.Register("lose", "lose", "Instantly loses the current match. Not implemented yet.", "Outcome", ctx => Stub(ctx, "lose"));
        registry.Register("complete-mission", "complete-mission", "Completes the current mission. Not implemented yet.", "Outcome", ctx => Stub(ctx, "complete-mission"));
    }

    private static void Stub(DebugCommandContext ctx, string name) {
        if (!ctx.RequireMatch(name)) {
            return;
        }

        ctx.NotImplementedYet(name);
    }
}

public static class TimeDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("set_game_speed", "set_game_speed <-10..20>", "Sets sim speed (-10..20, 1 = normal). Independent of day/night.", "Time", SetGameSpeed, "speed");
        registry.Register("set_day_night_cycle_speed", "set_day_night_cycle_speed <-10..20>", "Sets day/night speed (-10..20). Independent of sim speed.", "Time", SetDayNightSpeed);
        registry.Register("pause", "pause [on|off]", "Pauses or resumes the match. Not implemented yet.", "Time", ctx => {
            if (!ctx.RequireMatch("pause")) {
                return;
            }

            ctx.NotImplementedYet("pause");
        });
        registry.Register("freeze_time_at", "freeze_time_at <hh>", "Locks the clock at hour 0-23.", "Time", FreezeTimeAt);
    }

    private static void SetGameSpeed(DebugCommandContext ctx) {
        SetScale(ctx, "set_game_speed", get: () => ctx.Runtime.GameSpeedSetting, set: v => {
            ctx.Runtime.GameSpeedSetting = v;
            ctx.Runtime.SimSpeed = DebugTimeScale.Multiplier(v);
        });
    }

    private static void SetDayNightSpeed(DebugCommandContext ctx) {
        SetScale(ctx, "set_day_night_cycle_speed", get: () => ctx.Runtime.DayNightCycleSpeed, set: v => ctx.Runtime.DayNightCycleSpeed = v);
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
            ctx.PrintError("usage: " + name + " <-10..20>   (1 = normal)");
            return;
        }

        set(setting);
        ctx.Print(name + ": " + DebugTimeScale.Format(setting));
    }

    private static void FreezeTimeAt(DebugCommandContext ctx) {
        if (!ctx.RequireMatch("freeze_time_at")) {
            return;
        }

        if (ctx.Args.Count == 0) {
            if (ctx.Runtime.FrozenHour is { } locked) {
                ctx.Print("freeze_time_at: " + locked.ToString("00") + ":00 (cycle stopped)");
                return;
            }

            ctx.PrintError("usage: freeze_time_at <hh>   (24-hour, 0–23)");
            return;
        }

        if (!TryParseHour(ctx.Args[0], out var hour)) {
            ctx.PrintError("usage: freeze_time_at <hh>   (24-hour, 0–23)");
            return;
        }

        ctx.Runtime.FrozenHour = hour;
        ctx.Print("freeze_time_at: " + hour.ToString("00") + ":00 (day/night cycle stopped)");
    }

    internal static bool TryParseHour(string token, out int hour) {
        hour = 0;
        var text = token.Trim();
        var colon = text.IndexOf(':');
        if (colon >= 0) {
            text = text[..colon];
        }

        if (!int.TryParse(text, out var parsed) || parsed < 0 || parsed > 23) {
            return false;
        }

        hour = parsed;
        return true;
    }
}

public static class AiDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("ai", "ai [on|off]", "Enables or disables match AI. Not implemented yet.", "AI", ctx => {
            if (!ctx.RequireMatch("ai")) {
                return;
            }

            ctx.NotImplementedYet("ai");
        });
    }
}

public static class NetDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("net", "net status|hash", "Prints net status or lockstep hash. Not implemented yet.", "Net", ctx => ctx.NotImplementedYet("net"));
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
        registry.Register("render", "render lod|bounds|facings ...", "Toggles lod/bounds/facings debug. Not implemented yet.", "Render", ctx => ctx.NotImplementedYet("render"));
        registry.Register("activate_tile_grid", "activate_tile_grid [true|false]", "Shows or hides the isometric tile grid.", "Render", ActivateTileGrid);
        registry.Register(
            "show_collition_box",
            "show_collition_box [true|false]",
            "Shows or hides physics collision: unit circles and building ground footprints.",
            "Render",
            ShowCollisionBox,
            "show_collision_box");
        registry.Register("show_debug_info", "show_debug_info [true|false]", "Shows or hides the live gameplay debug overlay.", "Render", ShowDebugInfo);
        registry.Register("pan_unbound", "pan_unbound [true|false]", "Debug: pan to the outer red map edge and show red/blue bounds. Off = minimap and scroll stay inside the blue limit.", "Render", PanUnbound);
    }

    private static void ActivateTileGrid(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("activate_tile_grid: " + CoreDebugCommands.Flag(ctx.Runtime.ShowTileGrid));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: activate_tile_grid [true|false]");
            return;
        }

        ctx.Runtime.ShowTileGrid = parsed.Value;
        ctx.Print("activate_tile_grid: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void ShowCollisionBox(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("show_collition_box: " + CoreDebugCommands.Flag(ctx.Runtime.ShowCollisionBox));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: show_collition_box [true|false]");
            return;
        }

        ctx.Runtime.ShowCollisionBox = parsed.Value;
        ctx.Print("show_collition_box: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void ShowDebugInfo(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("show_debug_info: " + CoreDebugCommands.Flag(ctx.Runtime.ShowDebugInfo));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: show_debug_info [true|false]");
            return;
        }

        ctx.Runtime.ShowDebugInfo = parsed.Value;
        ctx.Runtime.PersistShowDebugInfo?.Invoke(parsed.Value);
        ctx.Print("show_debug_info: " + CoreDebugCommands.Flag(parsed.Value));
    }

    private static void PanUnbound(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("pan_unbound: " + CoreDebugCommands.Flag(ctx.Runtime.PanUnbound));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: pan_unbound [true|false]");
            return;
        }

        ctx.Runtime.PanUnbound = parsed.Value;
        ctx.Print("pan_unbound: " + CoreDebugCommands.Flag(parsed.Value));
    }
}

public static class AudioDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("audio", "audio listener viz|mute <bus>", "Listener viz or mute a bus. Not implemented yet.", "Audio", ctx => ctx.NotImplementedYet("audio"));
        registry.Register("hear_enemy_base", "hear_enemy_base [true|false]", "Hear enemy base-control VO (training, construction, barks). Off by default.", "Audio", HearEnemyBase);
    }

    private static void HearEnemyBase(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("hear_enemy_base: " + CoreDebugCommands.Flag(ctx.Runtime.HearEnemyBaseControl));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: hear_enemy_base [true|false]");
            return;
        }

        ctx.Runtime.HearEnemyBaseControl = parsed.Value;
        ctx.Print("hear_enemy_base: " + CoreDebugCommands.Flag(parsed.Value));
    }
}
