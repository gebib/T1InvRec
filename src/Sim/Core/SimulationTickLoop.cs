namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SimulationTickLoop.cs
 *
 * Fixed-step accumulator helper. Client feeds real-time dt; this says how many Step() calls to run.
 *
 * Uncapped render (400+ Hz) vs TickRateHz (10) is why the studio profiler shows a flat valley
 * (Simulation/Collision 0.000 ms) with a spike every ~10 render frames: Consume returns
 * 0 most Pump calls. That is not a background worker blocking the main thread.
 *
 * Catch-up is capped. A slow Step used to leave leftover accumulator so the next frame
 * immediately scheduled another full burst (spiral of death: 8 ticks every frame).
 * Surplus whole ticks are dropped after the cap — the sim stays deterministic; wall
 * clock simply lags until a tick fits the frame again.
 */

/// <summary>Converts real time into a whole number of sim ticks.</summary>
public sealed class SimulationTickLoop {
    public const int DefaultMaxSteps = 8;

    private double _accumulator;

    public SimulationTickLoop(int ticksPerSecond) {
        TickDuration = 1.0 / ticksPerSecond;
    }

    public double TickDuration { get; }

    public double Accumulator => _accumulator;

    /// <summary>0 at a completed tick, 1 just before the next. Render lerps with this.</summary>
    public float RenderAlpha {
        get {
            if (TickDuration <= 0) {
                return 0f;
            }

            return (float)Math.Clamp(_accumulator / TickDuration, 0.0, 1.0);
        }
    }

    /// <summary>Whole ticks queued after adding this frame's dt, before the cap.</summary>
    public int LastRequested { get; private set; }

    public int LastExecuted { get; private set; }

    public bool HitCatchUpCap { get; private set; }

    public int Consume(double deltaSeconds, int maxSteps = DefaultMaxSteps) {
        if (maxSteps < 1) {
            maxSteps = 1;
        }

        _accumulator += deltaSeconds;
        if (TickDuration <= 0) {
            LastRequested = 0;
            LastExecuted = 0;
            HitCatchUpCap = false;
            _accumulator = 0;
            return 0;
        }

        LastRequested = (int)(_accumulator / TickDuration);
        var steps = 0;
        while (_accumulator >= TickDuration && steps < maxSteps) {
            _accumulator -= TickDuration;
            steps++;
        }

        LastExecuted = steps;
        HitCatchUpCap = steps >= maxSteps && _accumulator >= TickDuration;
        if (HitCatchUpCap) {
            _accumulator = 0;
        }

        return steps;
    }
}
