namespace T1InvRec.Net.Lockstep;

/*
 * File: src/Net/Lockstep/InputDelayCalculator.cs
 *
 * Slice uses a fixed delay. LAN/fake-Steam can raise this later from RTT.
 */

/// <summary>Chooses lockstep input delay in ticks.</summary>
public sealed class InputDelayCalculator {
    public int DelayTicks { get; }

    public InputDelayCalculator(int delayTicks = 2) {
        DelayTicks = Math.Clamp(delayTicks, 0, 12);
    }
}
