using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Replay;

/*
 * File: src/Sim/Replay/ReplayPlayer.cs
 *
 * Replays a command log through a fresh Simulation and returns the end checksum.
 */

/// <summary>Headless replay of a recorded command log.</summary>
public sealed class ReplayPlayer {
    public StateChecksum Play(
        DefinitionRegistry data,
        MapDef map,
        int seed,
        IReadOnlyList<GameCommand> commands,
        int ticks,
        bool enableAi = false) {
        var sim = new Simulation(data, map, new SimulationSettings {
            Seed = seed,
            EnableAi = enableAi,
            HumanPlayerCount = enableAi ? 1 : 2
        });
        var i = 0;
        for (var t = 0; t < ticks; t++) {
            while (i < commands.Count && commands[i].TargetTick == sim.Tick) {
                sim.Enqueue(commands[i]);
                i++;
            }

            sim.Step();
        }

        return sim.Checksum();
    }
}
