namespace T1InvRec.Data.Debug.Commands;

/// <summary>
    ///     Command aliases for the Performance Analytics Dashboard system cuts.
///     <c>true</c> means that system is bypassed (same as a red flag in the profiler).
/// </summary>
public static class SimPerfCutCommands {
    public static void Register(DebugCommandRegistry registry) {
        registry.Register(
            "turn_off_ai",
            "turn_off_ai [isEnabled]",
            "When true, skip skirmish AI ticks. Commands and movement still run. Same switch as the profiler AI flag.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_ai", () => SimPerfCuts.TurnOffAi, v => SimPerfCuts.TurnOffAi = v));
        registry.Register(
            "turn_off_path_finding",
            "turn_off_path_finding [isEnabled]",
            "When true, skip A*, region path, flow fields, and terrain detour. Units still walk straight at Goal.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_path_finding", () => SimPerfCuts.TurnOffPathFinding, v => SimPerfCuts.TurnOffPathFinding = v));
        registry.Register(
            "turn_off_collision",
            "turn_off_collision [isEnabled]",
            "When true, skip separate / sidestep / make-way. Units may overlap. Does not crash.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_collision", () => SimPerfCuts.TurnOffCollision, v => SimPerfCuts.TurnOffCollision = v));
        registry.Register(
            "turn_off_spatial_queries",
            "turn_off_spatial_queries [isEnabled]",
            "When true, skip the hash grid. Nearby lookups scan living units. Safe with collision on or off.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_spatial_queries", () => SimPerfCuts.TurnOffSpatialQueries, v => SimPerfCuts.TurnOffSpatialQueries = v));
        registry.Register(
            "turn_off_combat",
            "turn_off_combat [isEnabled]",
            "When true, skip targeting and weapon ticks. Units still move.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_combat", () => SimPerfCuts.TurnOffCombat, v => SimPerfCuts.TurnOffCombat = v));
        registry.Register(
            "turn_off_movement",
            "turn_off_movement [isEnabled]",
            "When true, skip MoveUnits (steer, collision, path follow). Units stay put.",
            "Perf",
            ctx => Toggle(ctx, "turn_off_movement", () => SimPerfCuts.TurnOffMovement, v => SimPerfCuts.TurnOffMovement = v));
    }

    private static void Toggle(DebugCommandContext ctx, string name, Func<bool> get, Action<bool> set) {
        if (ctx.Args.Count == 0) {
            ctx.Print(name + ": " + CoreDebugCommands.Flag(get()));
            return;
        }

        var parsed = DebugLineParser.ParseToggle(ctx.Args[0]);
        if (parsed is null) {
            ctx.PrintError("usage: " + name + " [isEnabled]");
            return;
        }

        set(parsed.Value);
        ctx.Print(name + ": " + CoreDebugCommands.Flag(parsed.Value));
    }
}
