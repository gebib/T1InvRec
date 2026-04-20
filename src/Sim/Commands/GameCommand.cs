using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Commands;

/*
 * File: src/Sim/Commands/GameCommand.cs
 *
 * Lockstep-safe command payload. TargetTick is reserved for future net delay; local skirmish uses 0.
 */

/// <summary>One issued order for a future or current sim tick.</summary>
public readonly struct GameCommand {
    public CommandType Type { get; init; }
    public int PlayerId { get; init; }
    public int TargetTick { get; init; }
    public EntityId Source { get; init; }
    public EntityId Target { get; init; }
    public FixedVector2 Destination { get; init; }
    public string? DefId { get; init; }
}
