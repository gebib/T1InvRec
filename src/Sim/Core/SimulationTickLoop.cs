namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SimulationTickLoop.cs
 *
 * Fixed-step accumulator helper. Client feeds real-time dt; this says how many Step() calls to run.
 */

/// <summary>Converts real time into a whole number of sim ticks.</summary>
public sealed class SimulationTickLoop {
    private double _accumulator;

    public SimulationTickLoop(int ticksPerSecond) {
        TickDuration = 1.0 / ticksPerSecond;
    }

    public double TickDuration { get; }

    public int Consume(double deltaSeconds, int maxSteps = 8) {
        _accumulator += deltaSeconds;
        var steps = 0;
        while (_accumulator >= TickDuration && steps < maxSteps) {
            _accumulator -= TickDuration;
            steps++;
        }

        return steps;
    }
}
