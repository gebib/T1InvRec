using T1InvRec.Data.Enums;

namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SimulationSettings.cs
 *
 * Match rules for a vertical-slice instance. AI off for human vs human lockstep.
 */

public sealed class SimPlayerSlot {
    public int PlayerId { get; init; }
    public FactionId Faction { get; init; } = FactionId.NAAF;
    public bool IsHuman { get; init; }
    public int SpawnSlot { get; init; }
}

/// <summary>Per-match sim flags (not a platform concern).</summary>
public sealed class SimulationSettings {
    public bool EnableAi { get; init; } = true;
    public int Seed { get; init; } = 7;
    public int HumanPlayerCount { get; init; } = 1;
    public int StartingCredits { get; init; } = -1;
    public IReadOnlyList<SimPlayerSlot> Players { get; init; } = [];
}
