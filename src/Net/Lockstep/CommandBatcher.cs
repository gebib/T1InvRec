using T1InvRec.Sim.Commands;

namespace T1InvRec.Net.Lockstep;

/*
 * File: src/Net/Lockstep/CommandBatcher.cs
 *
 * Collects local orders issued during the current present frame.
 */

/// <summary>Accumulates local GameCommands for the next delayed tick.</summary>
public sealed class CommandBatcher {
    private readonly List<GameCommand> _pending = [];

    public void Add(GameCommand command) => _pending.Add(command);

    public IReadOnlyList<GameCommand> Drain() {
        var copy = _pending.ToArray();
        _pending.Clear();
        return copy;
    }
}
