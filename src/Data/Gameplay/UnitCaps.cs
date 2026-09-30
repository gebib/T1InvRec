namespace T1InvRec.Data.Gameplay;

/*
 * ADR 0004. Playable target is 8k @ 60 FPS (8 players → 1k each).
 * Hard cap is 10k living units when EnforceHard is true (default).
 * Debug: max_unit_limit_10k false lifts the cap for this process.
 */

/// <summary>Match-wide living-unit limits. Not story (embryos) and not ore deposits.</summary>
public static class UnitCaps {
    public const int Playable = 8_000;
    public const int Hard = 10_000;
    public const int PerPlayerAtPlayable = Playable / 8;
    /// <summary>Finite spawn command range when the 10k cap is off.</summary>
    public const int DebugSpawnCeiling = 100_000;

    /// <summary>Product default is on. <c>max_unit_limit_10k false</c> turns it off.</summary>
    public static bool EnforceHard { get; set; } = true;

    public static int SpawnMax => EnforceHard ? Hard : DebugSpawnCeiling;

    public static void Reset() {
        EnforceHard = true;
    }
}
