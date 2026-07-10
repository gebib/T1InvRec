using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class HarvesterLoopTests {
    [Fact]
    public void IdleHarvesterWithCargo_ReturnsToDropoff() {
        var (sim, harvester) = MatchHarvester();
        harvester.Order = UnitOrder.Idle;
        harvester.Cargo = 180;
        harvester.Path.Clear();
        harvester.RegionPath.Clear();
        for (var i = 0; i < 8; i++) {
            sim.Step();
            harvester = sim.Units.Get(harvester.Id)!;
            if (harvester.Order == UnitOrder.ReturnOre || harvester.Cargo == 0) {
                break;
            }
        }

        Assert.True(
            harvester.Order == UnitOrder.ReturnOre || harvester.Cargo == 0,
            $"ore truck sat Idle with cargo {harvester.Cargo}, order {harvester.Order}");
    }

    [Fact]
    public void HarvestWithStalePath_RepathsToOre() {
        var (sim, harvester) = MatchHarvester();
        var ore = sim.Economy.NearestOre(harvester.Position.TileX, harvester.Position.TileY);
        Assert.NotNull(ore);
        var away = WalkableFarFromOre(sim, 6);
        harvester.Position = FixedVector2.FromTile(away.X, away.Y);
        harvester.Order = UnitOrder.Harvest;
        harvester.Cargo = 0;
        harvester.NavAnchor = FixedVector2.FromTile(0, 0);
        harvester.Goal = FixedVector2.FromTile(0, 0);
        harvester.Path.Clear();
        harvester.Path.Add(FixedVector2.FromTile(0, 0));
        harvester.RegionPath.Clear();
        harvester.StuckTicks = 2;
        sim.Step();
        harvester = sim.Units.Get(harvester.Id)!;
        var want = sim.Economy.NearestOre(harvester.Position.TileX, harvester.Position.TileY);
        Assert.NotNull(want);
        Assert.Equal(UnitOrder.Harvest, harvester.Order);
        Assert.True(
            harvester.NavAnchor.TileX == want!.TileX && harvester.NavAnchor.TileY == want.TileY,
            $"stale harvest path was not replaced ({harvester.NavAnchor.TileX},{harvester.NavAnchor.TileY})");
    }

    [Fact]
    public void PlaceCursor_DoesNotCancelHarvestOrder() {
        var (sim, harvester) = MatchHarvester();
        var hq = sim.Buildings.FindHq(0);
        Assert.NotNull(hq);
        var spot = T1InvRec.Sim.Pathfinding.PlacementRules.FindSpot(
            sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq!.TileX, hq.TileY, 2, 2);
        Assert.True(spot.HasValue);
        harvester.Position = FixedVector2.FromTile(spot!.Value.X, spot.Value.Y);
        harvester.Order = UnitOrder.Harvest;
        harvester.Cargo = 40;
        sim.Enqueue(new GameCommand {
            Type = CommandType.PlaceCursor,
            PlayerId = 0,
            DefId = "naaf_power_plant",
            Destination = FixedVector2.FromTile(spot.Value.X, spot.Value.Y)
        });
        for (var i = 0; i < 20; i++) {
            sim.Step();
        }

        harvester = sim.Units.Get(harvester.Id)!;
        Assert.True(
            harvester.Order is UnitOrder.Harvest or UnitOrder.ReturnOre,
            $"placement shove left the ore truck on {harvester.Order}");
    }

    private static (Simulation Sim, UnitState Harvester) MatchHarvester() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var harvester = sim.Units.Alive.First(u => u.PlayerId == 0 && pack.Registry.Unit(u.DefId).CanHarvest);
        return (sim, harvester);
    }

    private static (int X, int Y) WalkableFarFromOre(Simulation sim, int minDist) {
        for (var y = 2; y < sim.Map.Height - 2; y++) {
            for (var x = 2; x < sim.Map.Width - 2; x++) {
                if (!sim.PathGrid.IsWalkable(x, y)) {
                    continue;
                }

                var node = sim.Economy.NearestOre(x, y);
                if (node is not null && Math.Abs(x - node.TileX) + Math.Abs(y - node.TileY) >= minDist) {
                    return (x, y);
                }
            }
        }

        return (8, 8);
    }
}
