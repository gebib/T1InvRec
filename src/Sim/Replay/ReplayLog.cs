using T1InvRec.Sim.Commands;

namespace T1InvRec.Sim.Replay;

/*
 * File: src/Sim/Replay/ReplayLog.cs
 *
 * Ordered command log for the match. Written during Simulation.Step.
 */

/// <summary>Records applied GameCommands for replay and desync dumps.</summary>
public sealed class ReplayLog {
    private readonly List<GameCommand> _commands = [];

    public IReadOnlyList<GameCommand> Commands => _commands;

    public void Record(GameCommand command) => _commands.Add(command);

    public void Clear() => _commands.Clear();
}
