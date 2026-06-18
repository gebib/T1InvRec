using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class DebugUnitSpawnerTests {
    [Fact]
    public void SpawnInfantry_PlacesFirstInfantryTabUnitOnEnemyFacingSide() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
        var before = sim.Units.Alive.Count(u => u.PlayerId == 0);
        var result = DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", 4);
        Assert.Contains("naaf_ranger_squad", result, StringComparison.Ordinal);
        var spawned = sim.Units.Alive.Where(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad").Skip(1).ToList();
        Assert.True(sim.Units.Alive.Count(u => u.PlayerId == 0) >= before + 4);
        Assert.True(spawned.Count >= 4);

        var hq = sim.Buildings.FindHq(0)!;
        var enemy = sim.Buildings.FindHq(1)!;
        var hqCx = hq.TileX + hq.FootprintW / 2;
        var hqCy = hq.TileY + hq.FootprintH / 2;
        var enemyCx = enemy.TileX + enemy.FootprintW / 2;
        var enemyCy = enemy.TileY + enemy.FootprintH / 2;
        var hqToEnemy = Math.Abs(hqCx - enemyCx) + Math.Abs(hqCy - enemyCy);
        foreach (var unit in spawned.Take(4)) {
            var toEnemy = Math.Abs(unit.Position.TileX - enemyCx) + Math.Abs(unit.Position.TileY - enemyCy);
            Assert.True(toEnemy <= hqToEnemy, "spawned infantry should sit on the enemy-facing side of the HQ");
        }
    }

    [Fact]
    public void SpawnVehicle_SpawnsFactionTank_NotHarvester() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
        var miners = sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_extractor");
        var result = DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "vehicles", 2);
        Assert.Contains("naaf_sentinel_tank", result, StringComparison.Ordinal);
        Assert.DoesNotContain("naaf_extractor", result, StringComparison.Ordinal);
        Assert.Equal(2, sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_sentinel_tank"));
        Assert.Equal(miners, sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_extractor"));
    }

    [Fact]
    public void SpawnSidebar_AcceptsZeroThroughMaxAndPlacesTheFullCount() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });

        Assert.Equal("spawn: 0", DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", 0));
        Assert.Contains("0..", DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", DebugUnitSpawner.MaxCount + 1), StringComparison.Ordinal);

        var before = sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad");
        var result = DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", 80);
        Assert.Contains("80×", result, StringComparison.Ordinal);
        Assert.Equal(before + 80, sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad"));
    }

    [Fact]
    public void SpawnSidebar_NegativeCount_RemovesNewestOfThatTab() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
        DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", 10);
        var afterSpawn = sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad");
        var result = DebugUnitSpawner.SpawnSidebar(sim, pack.Registry, 0, "infantry", -4);
        Assert.Contains("despawn: 4×", result, StringComparison.Ordinal);
        Assert.Equal(afterSpawn - 4, sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad"));
    }
}
