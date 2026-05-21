namespace T1InvRec.Data.Debug.Commands;

/// <summary>
///     Match cheats: spawn sidebar units. Handlers live here; sim work is <c>Sim.Debug</c>.
/// </summary>
public static class DebugSpawnCommands {
    public const int MaxCount = 60000;

    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "spawn_infantry",
            "spawn_infantry <n>",
            "Spawns n (0.." + MaxCount + ") of the first infantry-tab unit near the local HQ, on the side toward the enemy.",
            "DEBUG",
            ctx => Spawn(ctx, "infantry"));
        registry.Register(
            "spawn_vehicle",
            "spawn_vehicle <n>",
            "Spawns n (0.." + MaxCount + ") of the first vehicle-tab unit near the local HQ, on the side toward the enemy.",
            "DEBUG",
            ctx => Spawn(ctx, "vehicles"));
    }

    private static void Spawn(DebugCommandContext ctx, string tab) {
        if (!ctx.RequireMatch("spawn_" + (tab == "infantry" ? "infantry" : "vehicle"))) {
            return;
        }

        var name = tab == "infantry" ? "spawn_infantry" : "spawn_vehicle";
        if (ctx.Args.Count != 1 || !int.TryParse(ctx.Args[0], out var count) || count < 0 || count > MaxCount) {
            ctx.PrintError("usage: " + name + " <n> (0.." + MaxCount + ")");
            return;
        }

        if (ctx.Runtime.SpawnSidebarUnits is null) {
            ctx.PrintError(name + ": not wired");
            return;
        }

        ctx.Print(ctx.Runtime.SpawnSidebarUnits(tab, count));
    }
}
