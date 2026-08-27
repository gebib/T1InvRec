namespace T1InvRec.Data.Debug;

/// <summary>
///     Live isolate switches for bottleneck hunting. Default all false (systems run).
///     Simulation reads these every <c>Step</c>. A cut skips work only; stores stay valid.
///     Units may overlap or walk straight at Goal. Never throws.
/// </summary>
public static class SimPerfCuts {
    public static bool TurnOffAi;
    public static bool TurnOffPathFinding;
    public static bool TurnOffCollision;
    public static bool TurnOffSpatialQueries;
    public static bool TurnOffCombat;
    public static bool TurnOffMovement;

    /// <summary>Host assigns this so the profiler can persist prefs after a click.</summary>
    public static Action? Persist;

    public static void NotifyChanged() => Persist?.Invoke();

    public static void Reset() {
        TurnOffAi = false;
        TurnOffPathFinding = false;
        TurnOffCollision = false;
        TurnOffSpatialQueries = false;
        TurnOffCombat = false;
        TurnOffMovement = false;
    }
}
