namespace T1InvRec.Sim.Commands;

/*
 * File: src/Sim/Commands/CommandQueue.cs
 *
 * Per-tick buffer of GameCommands. Local skirmish enqueues for the current tick.
 */

/// <summary>Buffers commands keyed by target tick.</summary>
public sealed class CommandQueue {
    private readonly Dictionary<int, List<GameCommand>> _byTick = new();

    public void Enqueue(GameCommand command) {
        var tick = command.TargetTick;
        if (!_byTick.TryGetValue(tick, out var list)) {
            list = [];
            _byTick[tick] = list;
        }

        list.Add(command);
    }

    public IReadOnlyList<GameCommand> Dequeue(int tick) {
        if (!_byTick.Remove(tick, out var list)) {
            return Array.Empty<GameCommand>();
        }

        list.Sort(static (a, b) => {
            var c = a.PlayerId.CompareTo(b.PlayerId);
            if (c != 0) {
                return c;
            }

            c = ((int)a.Type).CompareTo((int)b.Type);
            if (c != 0) {
                return c;
            }

            c = a.Source.Value.CompareTo(b.Source.Value);
            return a.Destination.X.CompareTo(b.Destination.X);
        });
        return list;
    }
}
