using System.Diagnostics;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.AI;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class AiScaleTests {
    [Fact]
    public void Density_ClusterScoresHigherThanIsolated() {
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

        for (var i = 0; i < 8; i++) {
            sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(12 + i % 3, 12 + i / 3), 400);
        }

        sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(40, 40), 400);

        var density = new HostileDensity();
        density.Rebuild(sim.Map.Width, sim.Map.Height, 1, sim.Units, sim.Buildings, sim);
        Assert.True(density.Hostiles >= 9);
        Assert.True(density.Score(12, 12, 6) > density.Score(40, 40, 6));
    }

    [Fact]
    public void Density_2000Hostiles_StaysLinear() {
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
            sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(8 + i % 40, 8 + i / 40), 400);
        }

        var density = new HostileDensity();
        var sw = Stopwatch.StartNew();
        density.Rebuild(sim.Map.Width, sim.Map.Height, 1, sim.Units, sim.Buildings, sim);
        var sum = 0;
        foreach (var unit in sim.Units.Alive) {
            if (unit.PlayerId == 0) {
                sum += density.Score(unit.Position.TileX, unit.Position.TileY, 6);
            }
        }

        sw.Stop();
        Assert.True(density.Hostiles >= 2000);
        Assert.True(sum > 0);
        Assert.True(sw.ElapsedMilliseconds < 25, $"density retarget of 2000 hostiles took {sw.ElapsedMilliseconds} ms");
    }
}
