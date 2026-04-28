using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class GameplayCommandTests {
    [Fact]
    public void ToggleAlly_IsSymmetricAndNotSelf() {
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
        Assert.False(sim.Allied(0, 1));
        sim.ToggleAlly(0, 1);
        Assert.True(sim.Allied(0, 1));
        Assert.True(sim.Allied(1, 0));
        sim.ToggleAlly(0, 0);
        Assert.True(sim.Allied(0, 0));
    }

    [Fact]
    public void Deploy_TurnsMcvIntoHq() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var before = sim.Buildings.CountFor(0);
        var (tx, ty) = FindOpen(sim);
        var mcv = sim.Units.Create(0, "naaf_mcv", FixedVector2.FromTile(tx, ty), 400);
        sim.Enqueue(new GameCommand { Type = CommandType.Deploy, PlayerId = 0, Source = mcv.Id });
        sim.Step();
        Assert.False(sim.Units.Get(mcv.Id)?.Alive ?? false);
        Assert.True(sim.Buildings.CountFor(0) > before);
    }

    [Fact]
    public void Placement_BlocksUnitsAndRequiresRadius() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var hq = sim.Buildings.FindHq(0);
        Assert.NotNull(hq);
        var near = PlacementRules.FindSpot(sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq!.TileX, hq.TileY, 2);
        Assert.True(near.HasValue);
        var far = FindFar(sim, hq);
        Assert.False(sim.CanPlaceBuilding(0, far.X, far.Y, 2));
        var unit = sim.Units.Alive.First(u => u.PlayerId == 0);
        var tiles = sim.QueryPlacement(0, unit.Position.TileX, unit.Position.TileY, 1);
        Assert.Contains(tiles, t => t.Block == PlacementBlock.Unit);
    }

    [Fact]
    public void Placement_AllowsThreeTilesFromAnyOwnedBuilding_NotFour() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var hq = sim.Buildings.FindHq(0);
        Assert.NotNull(hq);
        var atThree = OffsetOpen(sim, hq!.TileX, hq.TileY, hq.Footprint, PlacementRules.BuildRadiusTiles);
        var atFour = OffsetOpen(sim, hq.TileX, hq.TileY, hq.Footprint, PlacementRules.BuildRadiusTiles + 1);
        Assert.True(atThree.HasValue);
        Assert.True(sim.CanPlaceBuilding(0, atThree!.Value.X, atThree.Value.Y, 2));
        Assert.True(atFour.HasValue);
        Assert.False(sim.CanPlaceBuilding(0, atFour!.Value.X, atFour.Value.Y, 2));

        var outpost = FindFar(sim, hq);
        sim.Buildings.Create(0, hq.DefId, outpost.X, outpost.Y, hq.Hp, 0, hq.Footprint);
        sim.PathGrid.SetBlocked(outpost.X, outpost.Y, hq.Footprint, true);
        var aroundOutpost = OffsetOpen(sim, outpost.X, outpost.Y, hq.Footprint, PlacementRules.BuildRadiusTiles);
        Assert.True(aroundOutpost.HasValue);
        Assert.True(sim.CanPlaceBuilding(0, aroundOutpost!.Value.X, aroundOutpost.Value.Y, 2));
    }

    [Fact]
    public void GroupMove_AssignsDistinctGoals() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var dest = FixedVector2.FromTile(20, 20);
        var hq = sim.Buildings.FindHq(0);
        var spawn = FixedVector2.FromTile((hq?.TileX ?? 8) + 6, (hq?.TileY ?? 8) + 1);
        sim.Units.Create(0, "naaf_ranger_squad", spawn, 80);
        sim.Units.Create(0, "naaf_ranger_squad", spawn + new FixedVector2(200, 0), 80);
        var movers = sim.Units.Alive.Where(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest).ToList();
        foreach (var unit in movers) {
            sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = unit.Id, Destination = dest });
        }

        sim.Step();
        var goals = movers.Select(u => (u.Goal.TileX, u.Goal.TileY)).ToHashSet();
        Assert.Equal(movers.Count, goals.Count);
    }

    [Fact]
    public void Ai_AttacksHumanOnCompetent() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = true,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1, Difficulty = AiDifficulty.Competent }
            ]
        });
        for (var i = 0; i < 12; i++) {
            sim.Step();
        }

        Assert.Contains(sim.Units.Alive, u =>
            u.PlayerId == 1 && !pack.Registry.Unit(u.DefId).CanHarvest && u.Order != UnitOrder.Idle);
    }

    private static (int X, int Y)? OffsetOpen(Simulation sim, int fromX, int fromY, int fromFootprint, int chebyshev) {
        const int place = 2;
        var size = Math.Max(1, fromFootprint);
        var candidates = new[] {
            (fromX + size - 1 + chebyshev, fromY),
            (fromX - chebyshev - (place - 1), fromY),
            (fromX, fromY + size - 1 + chebyshev),
            (fromX, fromY - chebyshev - (place - 1))
        };
        foreach (var (x, y) in candidates) {
            if (sim.CanPlace(x, y, place)) {
                return (x, y);
            }
        }

        return null;
    }

    private static (int X, int Y) FindFar(Simulation sim, BuildingState hq) {
        for (var y = 0; y < sim.Map.Height; y++) {
            for (var x = 0; x < sim.Map.Width; x++) {
                if (Math.Max(Math.Abs(x - hq.TileX), Math.Abs(y - hq.TileY)) > PlacementRules.BuildRadiusTiles + 4
                    && sim.CanPlace(x, y, 2)) {
                    return (x, y);
                }
            }
        }

        return (sim.Map.Width - 6, sim.Map.Height - 6);
    }

    private static (int X, int Y) FindOpen(Simulation sim) {
        for (var y = 4; y < sim.Map.Height - 4; y++) {
            for (var x = 4; x < sim.Map.Width - 4; x++) {
                if (sim.CanPlace(x, y, 4)) {
                    return (x, y);
                }
            }
        }

        return (10, 10);
    }
}
