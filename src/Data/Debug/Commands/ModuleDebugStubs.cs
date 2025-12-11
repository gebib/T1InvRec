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
        registry.Register("god", "god [on|off]", "God", ctx => Stub(ctx, "god"));
        registry.Register("give", "give <resource> <n>", "God", ctx => Stub(ctx, "give"));
        registry.Register("spawn", "spawn <defId> [count]", "God", ctx => Stub(ctx, "spawn"));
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
        registry.Register("fog", "fog reveal|reset", "Fog", ctx => {
            if (!ctx.RequireMatch("fog")) {
                return;
            }

            ctx.NotImplementedYet("fog");
        });
    }
}

public static class OutcomeDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("win", "win", "Outcome", ctx => Stub(ctx, "win"));
        registry.Register("lose", "lose", "Outcome", ctx => Stub(ctx, "lose"));
        registry.Register("complete-mission", "complete-mission", "Outcome", ctx => Stub(ctx, "complete-mission"));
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
        registry.Register("speed", "speed [0.5|1|2|4]", "Time", ctx => {
            if (!ctx.RequireMatch("speed")) {
                return;
            }

            ctx.NotImplementedYet("speed");
        });
        registry.Register("pause", "pause [on|off]", "Time", ctx => {
            if (!ctx.RequireMatch("pause")) {
                return;
            }

            ctx.NotImplementedYet("pause");
        });
    }
}

public static class AiDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("ai", "ai [on|off]", "AI", ctx => {
            if (!ctx.RequireMatch("ai")) {
                return;
            }

            ctx.NotImplementedYet("ai");
        });
    }
}

public static class NetDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("net", "net status|hash", "Net", ctx => ctx.NotImplementedYet("net"));
    }
}

public static class SaveDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("save", "save [slot]", "Save", ctx => ctx.NotImplementedYet("save"));
        registry.Register("load", "load [slot]", "Save", ctx => ctx.NotImplementedYet("load"));
    }
}

public static class RenderDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("render", "render lod|bounds|facings ...", "Render", ctx => ctx.NotImplementedYet("render"));
    }
}

public static class AudioDebugCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register("audio", "audio listener viz|mute <bus>", "Audio", ctx => ctx.NotImplementedYet("audio"));
    }
}
