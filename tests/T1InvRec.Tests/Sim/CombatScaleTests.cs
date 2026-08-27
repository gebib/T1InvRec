using T1InvRec.Data.Debug;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

[Collection("RtsProfilerStatic")]
public sealed class CombatScaleTests {
    [Fact]
    public void SameFactionCrowd_AcquireIsCheap() {
        SimPerfCuts.Reset();
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });

        for (var i = 0; i < 2000; i++) {
            sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(10 + i % 28, 10 + i / 28), 400);
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 8; i++) {
            sim.Step();
        }

        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds < 200, $"2000 idle same-faction tanks took {sw.ElapsedMilliseconds} ms for 8 ticks");
    }
}
