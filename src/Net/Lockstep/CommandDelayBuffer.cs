using T1InvRec.Sim.Commands;

namespace T1InvRec.Net.Lockstep;

/*
 * File: src/Net/Lockstep/CommandDelayBuffer.cs
 *
 * Holds per-player command batches until the local confirmed tick catches up.
 */

/// <summary>Stores incoming/local batches keyed by tick and player.</summary>
public sealed class CommandDelayBuffer {
    private readonly Dictionary<(int tick, int player), IReadOnlyList<GameCommand>> _batches = [];

    public void Store(int tick, int playerId, IReadOnlyList<GameCommand> commands) {
        _batches[(tick, playerId)] = commands;
    }

    public bool TryTake(int tick, int playerId, out IReadOnlyList<GameCommand> commands) {
        return _batches.Remove((tick, playerId), out commands!);
    }

    public bool Has(int tick, int playerId) => _batches.ContainsKey((tick, playerId));
}
