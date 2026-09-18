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
 * Valley render frames (Consume returns 0) skip Snapshot — the world did not change.
 */

/// <summary>Wires sim tick and snapshot for the playing state.</summary>
public sealed class ClientGameLoop {
    public Simulation? Sim { get; private set; }
    public LockstepSession? Session { get; private set; }
    public SimSnapshot? Snapshot { get; private set; }
    public SimulationTickLoop? TickLoop { get; private set; }

    public void StartOffline(DefinitionRegistry data, string mapId, int seed, SimulationSettings? settings = null) {
        Stop();
        var map = data.Map(SkirmishKit.RuntimeMapId(mapId, data));
        Sim = new Simulation(data, map, settings ?? new SimulationSettings { Seed = seed, EnableAi = true, HumanPlayerCount = 1 });
        Session = LockstepSession.LocalOffline(0);
        TickLoop = new SimulationTickLoop(data.Balance.TicksPerSecond);
        Snapshot = Sim.Snapshot();
    }

    public void Stop() {
        Sim = null;
        Session = null;
        Snapshot = null;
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

        if (steps == 0) {
            return;
        }

        using (RtsProfiler.Scope("Snapshot")) {
            Snapshot = Sim.Snapshot();
        }
    }

    /// <summary>Rebuilds the presentation snapshot without advancing the sim (debug cheats).</summary>
    public void CaptureSnapshot() {
        if (Sim is not null) {
            Snapshot = Sim.Snapshot();
        }
    }
}
