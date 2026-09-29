namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/TickBucket.cs
 *
 * Deterministic frame-modulo stagger. Spreads work that is allowed to lag
 * (vision, scans) across sequential sim ticks so one Step does not run every
 * unit's heavy query on the same tick.
 *
 * Do not stride collision resolve. At 10 Hz a stride of 2 leaves overlaps for
 * 200 ms and tanks clip. Cheap broad-phase (SpatialGrid) is what flattens the
 * Collision spike; this helper is for work that can wait one tick.
 *
 * The dashboard's rhythmic mountains on valley frames (Collision 0.000 ms) are
 * SimulationTickLoop returning 0 most render frames — not a worker thread.
 */

/// <summary>Lockstep-safe tick interleaving. No allocations.</summary>
public static class TickBucket {
    /// <summary>Run on every sim tick. Use for collision after SpatialGrid is in place.</summary>
    public const int EveryTick = 1;

    /// <summary>Half the units per tick. Fog reveal is sticky, so a 100 ms delay is fine.</summary>
    public const int VisionStride = 2;

    /// <summary>AI players expand / train / attack on alternating ticks so eight opponents do not spike together.</summary>
    public const int AiStride = 2;

    /// <summary>Idle acquire can wait; firing with a live target still runs every tick.</summary>
    public const int CombatAcquireStride = 4;

    /// <summary>
    /// True when <paramref name="entityId"/> is due on <paramref name="tick"/>.
    /// Stride 1 is always due. Partition is <c>(id % stride) == (tick % stride)</c>
    /// so each entity runs exactly once per stride, evenly across the rotation.
    /// </summary>
    public static bool Due(int tick, int entityId, int stride) {
        if (stride <= EveryTick) {
            return true;
        }

        var s = stride;
        var id = entityId < 0 ? -entityId : entityId;
        var t = tick < 0 ? -tick : tick;
        return (id % s) == (t % s);
    }
}
