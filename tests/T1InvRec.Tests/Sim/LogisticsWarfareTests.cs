using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;

namespace T1InvRec.Tests.Sim;

public sealed class LogisticsWarfareTests {
    [Fact]
    public void Superweapon_DoesNotAutoTurret_AndBlastDamages() {
        var sim = LogiSim();
        IdleArmy(sim);
        var sw = sim.Buildings.Create(0, "naaf_antimatter", 5, 2, 900, 0, 2, 2);
        sw.Cooldown = 0;
        var foe = sim.Units.Create(1, "acf_red_guard", FixedVector2.FromTile(8, 5), 120);
        var hpBefore = foe.Hp;
        sim.Step();
        Assert.True(foe.Alive);
        Assert.Equal(hpBefore, foe.Hp);

        sim.Enqueue(new GameCommand {
            Type = CommandType.FireSuperweapon,
            PlayerId = 0,
            Source = sw.Id,
            Destination = foe.Position
        });
        sim.Step();
        Assert.True(sw.Cooldown > 0);
        Assert.True(!foe.Alive || foe.Hp < hpBefore);
        Assert.Contains(sim.LastWorldEvents, e => e.Kind is "explode" or "sw_fire");
    }

    [Fact]
    public void Engineer_InstantlyRepairsDamagedBuilding() {
        var sim = LogiSim();
        var hq = sim.Buildings.FindHq(0)!;
        hq.Hp = 100;
        var engineer = sim.Units.Create(0, "naaf_combat_engineer", FixedVector2.FromTile(hq.TileX + hq.FootprintW, hq.TileY), 100);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Repair,
            PlayerId = 0,
            Source = engineer.Id,
            Target = hq.Id
        });
        sim.Step();
        Assert.True(hq.Hp > 100);
    }

    [Fact]
    public void ContainerTruck_DeathDropsClaimableBoxAndBurns() {
        var sim = LogiSim();
        IdleArmy(sim);
        var truck = sim.Units.Create(0, "naaf_container_truck", FixedVector2.FromTile(8, 4), 50);
        truck.Cargo = 1;
        var raider = sim.Units.Create(1, "acf_red_guard", FixedVector2.FromTile(8, 5), 120);
        raider.Target = truck.Id;
        truck.Hp = 1;
        var boxesBefore = sim.Containers.Alive.Count;
        sim.Enqueue(new GameCommand {
            Type = CommandType.Attack,
            PlayerId = 1,
            Source = raider.Id,
            Target = truck.Id,
            Destination = truck.Position
        });
        for (var i = 0; i < 40 && truck.WreckTicks == 0 && truck.Alive; i++) {
            sim.Step();
        }

        Assert.True(truck.WreckTicks > 0 || sim.Units.Get(truck.Id) is { WreckTicks: > 0 });
        Assert.True(sim.Containers.Alive.Count > boxesBefore);
        var box = sim.Containers.At(truck.Position.TileX, truck.Position.TileY) ?? sim.Containers.Alive[^1];
        var finder = sim.Units.Create(1, "acf_red_guard", FixedVector2.FromTile(box.TileX, box.TileY), 120);
        sim.Step();
        Assert.Equal(1, box.OwnerPlayerId);
        Assert.NotNull(finder);
    }

    [Fact]
    public void Bridge_DamageBlocksLand_RepairRestores() {
        var sim = LogiSim();
        Assert.True(sim.PathGrid.IsWalkable(14, 15));
        Assert.False(sim.PathGrid.IsNavalWalkable(14, 15));
        sim.Bridges.ApplyDamage(sim.PathGrid, 12, 15, 9999);
        Assert.False(sim.PathGrid.IsWalkable(12, 15));
        Assert.True(sim.PathGrid.IsNavalWalkable(12, 15));
        var engineer = sim.Units.Create(0, "naaf_combat_engineer", FixedVector2.FromTile(11, 15), 100);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Repair,
            PlayerId = 0,
            Source = engineer.Id,
            Destination = FixedVector2.FromTile(12, 15)
        });
        sim.Step();
        Assert.True(sim.PathGrid.IsWalkable(12, 15));
        Assert.Equal(sim.Bridges.At(12, 15)!.MaxHp, sim.Bridges.At(12, 15)!.Hp);
    }

    [Fact]
    public void PatrolBoat_PathsOnWater() {
        var sim = LogiSim();
        var boat = sim.Units.Create(0, "naaf_patrol_boat", FixedVector2.FromTile(14, 4), 300);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = boat.Id,
            Destination = FixedVector2.FromTile(14, 10)
        });
        for (var i = 0; i < 80; i++) {
            sim.Step();
        }

        Assert.True(boat.Position.TileY > 5);
        Assert.True(sim.PathGrid.IsNavalWalkable(boat.Position.TileX, boat.Position.TileY));
    }

    [Fact]
    public void NavalYard_RequiresAdjacentWater() {
        var sim = LogiSim();
        var hq = sim.Buildings.FindHq(0)!;
        var inland = PlacementRules.FindSpot(sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq.TileX, hq.TileY, 2);
        Assert.True(inland.HasValue);
        Assert.False(sim.CanPlaceBuilding(0, inland.Value.X, inland.Value.Y, 2, 2, requireShore: true));
        Assert.True(sim.PathGrid.AdjacentWater(10, 4, 2, 2));
        Assert.False(sim.PathGrid.AdjacentWater(3, 3, 2, 2));
    }

    private static void IdleArmy(Simulation sim) {
        foreach (var unit in sim.Units.Alive.ToArray()) {
            sim.Units.Kill(unit);
        }
    }

    private static Simulation LogiSim() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = new MapDef {
            Id = "logi",
            Width = 32,
            Height = 32,
            PlayableX = 0,
            PlayableY = 0,
            PlayableW = 32,
            PlayableH = 32,
            Spawns = [
                new MapSpawnDef { Slot = 0, X = 2, Y = 2 },
                new MapSpawnDef { Slot = 1, X = 28, Y = 28 }
            ],
            WaterRects = [new MapRectDef { X = 12, Y = 0, W = 8, H = 32 }],
            BridgeRects = [new MapRectDef { X = 12, Y = 15, W = 8, H = 2 }]
        };
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 50000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
    }
}
