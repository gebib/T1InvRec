using System.Diagnostics;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Loading;
using T1InvRec.Net.Lockstep;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Client.Core;

/*
 * File: src/Client/Core/ClientGameLoop.cs
 *
 * Single-player match orchestration: offline lockstep (delay 0) → Simulation.Step → snapshot.
 * Valley render frames (Consume returns 0) skip a new Snapshot — the world did not change —
 * but View still lerps unit XY with TickLoop.RenderAlpha so motion is not 10 Hz stutter.
 */

/// <summary>Wires sim tick and snapshot for the playing state.</summary>
public sealed class ClientGameLoop {
    private readonly SnapshotInterp _interp = new();

    public Simulation? Sim { get; private set; }
    public LockstepSession? Session { get; private set; }
    public SimSnapshot? Snapshot { get; private set; }
    public SimSnapshot? PreviousSnapshot { get; private set; }
    /// <summary>Last tick, with unit positions blended toward the next tick for draw/input.</summary>
    public SimSnapshot? View { get; private set; }
    public SimulationTickLoop? TickLoop { get; private set; }

    public void StartOffline(DefinitionRegistry data, string mapId, int seed, SimulationSettings? settings = null) {
        Stop();
        var map = data.Map(SkirmishKit.RuntimeMapId(mapId, data));
        Sim = new Simulation(data, map, settings ?? new SimulationSettings { Seed = seed, EnableAi = true, HumanPlayerCount = 1 });
        Session = LockstepSession.LocalOffline(0);
        TickLoop = new SimulationTickLoop(data.Balance.TicksPerSecond);
        Snapshot = Sim.Snapshot();
        PreviousSnapshot = Snapshot;
        View = Snapshot;
    }

    public void Stop() {
        Sim = null;
        Session = null;
        Snapshot = null;
        PreviousSnapshot = null;
        View = null;
        TickLoop = null;
    }

    public void Pump(double dt, Action<string, int, int, int>? worldAudio) {
        if (Sim is null || Session is null || TickLoop is null) {
            return;
        }

        using var pumpScope = RtsProfiler.Scope("SimPump");
        var steps = TickLoop.Consume(dt);
        var tickStart = steps > 0 ? Stopwatch.GetTimestamp() : 0L;
        var ran = 0;
        for (var i = 0; i < steps; i++) {
            var tick = Sim.Tick;
            Session.BeginFrame(tick);
            if (!Session.TryAdvance(tick, out var commands)) {
                break;
            }

            foreach (var command in commands) {
                Sim.Enqueue(command);
            }

            Sim.Step();
            ran++;
            if (worldAudio is not null) {
                foreach (var (kind, pos, playerId) in Sim.LastWorldEvents) {
                    worldAudio(kind, pos.X, pos.Y, playerId);
                }
            }
        }

        var tickMs = 0f;
        if (ran > 0) {
            tickMs = (float)((Stopwatch.GetTimestamp() - tickStart) * 1000.0 / Stopwatch.Frequency / ran);
        }

        RtsProfiler.NoteSimPump(
            TickLoop.LastRequested,
            ran,
            TickLoop.Accumulator * 1000.0,
            TickLoop.HitCatchUpCap,
            tickMs);

        if (ran == 1) {
            PreviousSnapshot = Snapshot;
            using (RtsProfiler.Scope("Snapshot")) {
                Snapshot = Sim.Snapshot();
            }
        } else if (ran > 1) {
            using (RtsProfiler.Scope("Snapshot")) {
                Snapshot = Sim.Snapshot();
            }

            PreviousSnapshot = Snapshot;
        }

        RefreshView();
    }

    /// <summary>Rebuilds the presentation snapshot without advancing the sim (debug cheats).</summary>
    public void CaptureSnapshot() {
        if (Sim is null) {
            return;
        }

        Snapshot = Sim.Snapshot();
        PreviousSnapshot = Snapshot;
        RefreshView();
    }

    private void RefreshView() {
        if (Snapshot is null) {
            View = null;
            return;
        }

        var previous = PreviousSnapshot;
        if (previous is null || ReferenceEquals(previous, Snapshot) || TickLoop is null) {
            View = Snapshot;
            return;
        }

        using (RtsProfiler.Scope("Interp")) {
            View = _interp.Blend(previous, Snapshot, TickLoop.RenderAlpha);
        }
    }
}
