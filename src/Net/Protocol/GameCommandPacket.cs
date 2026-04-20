using T1InvRec.Sim.Commands;

namespace T1InvRec.Net.Protocol;

/*
 * File: src/Net/Protocol/GameCommandPacket.cs
 *
 * One player's command batch for a target tick (empty list = no orders).
 */

/// <summary>Wire batch of commands for one tick from one player.</summary>
public sealed class GameCommandPacket {
    public int Tick { get; init; }
    public int PlayerId { get; init; }
    public IReadOnlyList<GameCommand> Commands { get; init; } = [];
}
