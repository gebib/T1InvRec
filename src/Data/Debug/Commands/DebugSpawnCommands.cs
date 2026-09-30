using T1InvRec.Data.Gameplay;

namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Match cheats: spawn sidebar units. Handlers live here; sim work is <c>Sim.Debug</c>.
/// </summary>
public static class DebugSpawnCommands {
    public static int MaxCount => UnitCaps.SpawnMax;

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "max_unit_limit_10k",
            "max_unit_limit_10k [isEnabled]",
            "Enforces the 10,000 living-unit hard cap (ADR 0004). On by default. false lets debug spawn and train go past 10k.",
            "DEBUG",
            SetMaxUnitLimit);
        registry.Register(
            "spawn_infantry",
            "spawn_infantry <intNumber>",
            "Spawns n of the first infantry-tab unit near the local HQ (enemy-facing). Negative n removes that many of the same unit, newest first.",
            "DEBUG",
            ctx => Spawn(ctx, "infantry"));
        registry.Register(
            "spawn_vehicle",
            "spawn_vehicle <intNumber>",
            "Spawns n tanks near the local HQ (enemy-facing). Negative n removes that many of the same tank, newest first.",
            "DEBUG",
            ctx => Spawn(ctx, "vehicles"));
    }

    private static void SetMaxUnitLimit(DebugCommandContext ctx) {
        if (ctx.Args.Count == 0) {
            ctx.Print("max_unit_limit_10k: " + CoreDebugCommands.Flag(UnitCaps.EnforceHard));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: max_unit_limit_10k [isEnabled]");
            return;
        }

        UnitCaps.EnforceHard = parsed.Value;
        ctx.Print("max_unit_limit_10k: " + CoreDebugCommands.Flag(UnitCaps.EnforceHard));
    }

    private static void Spawn(DebugCommandContext ctx, string tab) {
        if (!ctx.RequireMatch("spawn_" + (tab == "infantry" ? "infantry" : "vehicle"))) {
            return;
        }

        var name = tab == "infantry" ? "spawn_infantry" : "spawn_vehicle";
        if (ctx.Args.Count != 1 || !int.TryParse(ctx.Args[0], out var count) || count < -MaxCount || count > MaxCount) {
            ctx.PrintError("usage: " + name + " <intNumber> (-" + MaxCount + ".." + MaxCount + ")");
            return;
        }

        if (ctx.Runtime.SpawnSidebarUnits is null && ctx.Runtime.BeginSpawnWork is null) {
            ctx.PrintError(name + ": not wired");
            return;
        }

        if (ctx.Session.PumpWorkExternally && ctx.Runtime.BeginSpawnWork is { } begin) {
            var work = begin(tab, count);
            if (work is not null) {
                ctx.Session.EnqueueWork(work);
                return;
            }
        }

        if (ctx.Runtime.SpawnSidebarUnits is null) {
            ctx.PrintError(name + ": not wired");
            return;
        }

        ctx.Print(ctx.Runtime.SpawnSidebarUnits(tab, count));
    }
}
