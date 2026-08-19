namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SimulationTickLoop.cs
 *
 * Fixed-step accumulator helper. Client feeds real-time dt; this says how many Step() calls to run.
 *
 * Uncapped render (400+ Hz) vs TickRateHz (10) is why t1_profiler shows a flat valley
 * (Simulation/Collision 0.000 ms) with a spike every ~10 render frames: Consume returns
 * 0 most Pump calls. That is not a background worker blocking the main thread.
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
