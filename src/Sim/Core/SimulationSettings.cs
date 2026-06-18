using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;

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
    public int Team { get; init; }
    public AiDifficulty Difficulty { get; init; } = AiDifficulty.Competent;
}

/// <summary>Per-match sim flags (not a platform concern).</summary>
public sealed class SimulationSettings {
    public bool EnableAi { get; init; } = true;
    public int Seed { get; init; } = 7;
    public int HumanPlayerCount { get; init; } = 1;
    public int StartingCredits { get; init; } = -1;
    public IReadOnlyList<SimPlayerSlot> Players { get; init; } = [];
}
