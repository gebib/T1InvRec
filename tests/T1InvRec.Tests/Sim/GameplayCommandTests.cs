using T1InvRec.Data.Debug;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

[Collection("RtsProfilerStatic")]
public sealed class GameplayCommandTests : IDisposable {
    public GameplayCommandTests() {
        SimPerfCuts.Reset();
    }

    public void Dispose() {
        SimPerfCuts.Reset();
    }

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
    public void PlaceCursor_MovesIdleUnitOffFootprint() {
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
        var spot = PlacementRules.FindSpot(sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq!.TileX, hq.TileY, 2, 2);
        Assert.True(spot.HasValue);
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var blocker = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(spot!.Value.X, spot.Value.Y), infantry.Hp);
        blocker.Order = UnitOrder.Idle;
        Assert.False(sim.CanPlaceBuilding(0, spot.Value.X, spot.Value.Y, 2, 2));
        sim.Enqueue(new GameCommand {
            Type = CommandType.PlaceCursor,
            PlayerId = 0,
            DefId = "naaf_power_plant",
            Destination = FixedVector2.FromTile(spot.Value.X, spot.Value.Y)
        });
        var walked = false;
        for (var i = 0; i < 50; i++) {
            sim.Step();
            var now = sim.Units.Get(blocker.Id)!;
            walked |= now.Moving;
            if (!BuildingFootprint.Contains(spot.Value.X, spot.Value.Y, 2, 2, now.Position.TileX, now.Position.TileY)) {
                break;
            }
        }

        var after = sim.Units.Get(blocker.Id)!;
        Assert.False(
            BuildingFootprint.Contains(spot.Value.X, spot.Value.Y, 2, 2, after.Position.TileX, after.Position.TileY),
            "idle unit should leave the building footprint while the place cursor is over it");
        Assert.True(walked, "vacating unit should play a walk");
        Assert.True(sim.CanPlaceBuilding(0, spot.Value.X, spot.Value.Y, 2, 2));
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
    public void Placement_OccupiesOnlyRequiredTiles_AllowsEdgeAdjacent() {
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
        var spot = PlacementRules.FindSpot(sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq!.TileX, hq.TileY, 2, 2);
        Assert.True(spot.HasValue);
        var ox = spot!.Value.X;
        var oy = spot.Value.Y;
        sim.Buildings.Create(0, "naaf_power_plant", ox, oy, 800, 0, 2, 2);
        sim.PathGrid.SetBlocked(ox, oy, 2, 2, true);

        Assert.True(sim.Buildings.Occupies(ox, oy));
        Assert.True(sim.Buildings.Occupies(ox + 1, oy + 1));
        Assert.False(sim.Buildings.Occupies(ox + 2, oy));
        Assert.False(sim.CanPlace(ox + 1, oy, 2, 2));

        var east = sim.CanPlace(ox + 2, oy, 2, 2);
        var south = sim.CanPlace(ox, oy + 2, 2, 2);
        var west = sim.CanPlace(ox - 2, oy, 2, 2);
        var north = sim.CanPlace(ox, oy - 2, 2, 2);
        Assert.True(east || south || west || north);

        var yard = PlacementRules.FindSpot(sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq.TileX, hq.TileY, 3, 2);
        Assert.True(yard.HasValue);
        var yx = yard!.Value.X;
        var yy = yard.Value.Y;
        sim.Buildings.Create(0, "naaf_naval_yard", yx, yy, 900, 0, 3, 2);
        sim.PathGrid.SetBlocked(yx, yy, 3, 2, true);
        Assert.True(BuildingFootprint.Contains(yx, yy, 3, 2, yx + 2, yy + 1));
        Assert.False(BuildingFootprint.Contains(yx, yy, 3, 2, yx + 2, yy + 2));
        Assert.False(sim.CanPlace(yx + 1, yy, 2, 2));
        Assert.True(
            sim.CanPlace(yx, yy + 2, 2, 2)
            || sim.CanPlace(yx + 3, yy, 2, 2)
            || sim.CanPlace(yx - 2, yy, 2, 2)
            || sim.CanPlace(yx, yy - 2, 2, 2));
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
    public void FormUp_KeepsExactGoals() {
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
        var spawn = FixedVector2.FromTile((hq?.TileX ?? 8) + 6, (hq?.TileY ?? 8) + 1);
        var a = sim.Units.Create(0, "naaf_ranger_squad", spawn, 80);
        var b = sim.Units.Create(0, "naaf_ranger_squad", spawn + new FixedVector2(200, 0), 80);
        var destA = spawn + new FixedVector2(8 * FixedVector2.UnitsPerTile, 0);
        var destB = spawn + new FixedVector2(10 * FixedVector2.UnitsPerTile, 200);
        sim.Enqueue(new GameCommand { Type = CommandType.FormUp, PlayerId = 0, Source = a.Id, Destination = destA });
        sim.Enqueue(new GameCommand { Type = CommandType.FormUp, PlayerId = 0, Source = b.Id, Destination = destB });
        sim.Step();
        Assert.Equal(destA, a.Goal);
        Assert.Equal(destB, b.Goal);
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

    [Fact]
    public void Ai_StartsWithSameOpeningForceAndCreditsAsHuman() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = true,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1, Difficulty = AiDifficulty.ExtinctionEvent }
            ]
        });
        Assert.Equal(1, CountInfantry(sim, pack.Registry, 0));
        Assert.Equal(1, CountInfantry(sim, pack.Registry, 1));
        Assert.Equal(sim.Economy.Credits(0), sim.Economy.Credits(1));
        Assert.Equal(8000, sim.Economy.Credits(1));
    }

    [Fact]
    public void Ai_TrainsInfantryFromCompletedBarracks() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = true,
            HumanPlayerCount = 1,
            StartingCredits = 20000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1, Difficulty = AiDifficulty.ExtinctionEvent }
            ]
        });
        var startIds = sim.Units.Alive
            .Where(u => u.PlayerId == 1 && pack.Registry.Unit(u.DefId).Category == "infantry")
            .Select(u => u.Id)
            .ToHashSet();
        Assert.Single(startIds);

        BuildingState? barracks = null;
        List<UnitState> trained = [];
        for (var i = 0; i < 2500 && trained.Count == 0; i++) {
            sim.Step();
            barracks = sim.Buildings.Alive.FirstOrDefault(b =>
                b.PlayerId == 1 && b.IsComplete && pack.Registry.Building(b.DefId).Role == "barracks");
            trained = sim.Units.Alive
                .Where(u => u.PlayerId == 1
                            && pack.Registry.Unit(u.DefId).Category == "infantry"
                            && !startIds.Contains(u.Id))
                .ToList();
            if (barracks is null) {
                Assert.Empty(trained);
            }
        }

        Assert.NotNull(barracks);
        Assert.NotEmpty(trained);
        foreach (var unit in trained) {
            var dist = TileDist(unit.Position.TileX, unit.Position.TileY, barracks!.TileX, barracks.TileY);
            Assert.True(dist <= 12, $"trained infantry spawned {dist} tiles from barracks, not from the producer");
        }
    }

    [Fact]
    public void MoveOrders_FollowOwnDestination_NotLastFlowField() {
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
        var hq = sim.Buildings.FindHq(0);
        Assert.NotNull(hq);
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var spawn = WalkableToward(sim, infantry.Position.TileX, infantry.Position.TileY, 1, 0, 2);
        var a = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(spawn.X, spawn.Y), infantry.Hp);
        var bPos = WalkableToward(sim, spawn.X, spawn.Y, 0, 1, 1);
        var b = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(bPos.X, bPos.Y), infantry.Hp);
        var destA = WalkableToward(sim, spawn.X, spawn.Y, 1, 0, 8);
        var destB = WalkableToward(sim, spawn.X, spawn.Y, 0, 1, 8);
        Assert.True(TileDist(spawn.X, spawn.Y, destA.X, destA.Y) >= 4);
        Assert.True(TileDist(spawn.X, spawn.Y, destB.X, destB.Y) >= 4);
        Assert.NotEqual(destA, destB);
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = a.Id, Destination = FixedVector2.FromTile(destA.X, destA.Y) });
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = b.Id, Destination = FixedVector2.FromTile(destB.X, destB.Y) });
        var harvester = sim.Units.Alive.First(u => u.PlayerId == 0 && pack.Registry.Unit(u.DefId).CanHarvest);
        var enemyHq = sim.Buildings.FindHq(1);
        if (enemyHq is not null) {
            sim.Enqueue(new GameCommand {
                Type = CommandType.Harvest,
                PlayerId = 0,
                Source = harvester.Id,
                Destination = FixedVector2.FromTile(enemyHq.TileX, enemyHq.TileY)
            });
        }

        var startA = a.Position;
        var startB = b.Position;
        for (var i = 0; i < 40; i++) {
            sim.Step();
        }

        var afterA = sim.Units.Get(a.Id)!;
        var afterB = sim.Units.Get(b.Id)!;
        Assert.True(TileDist(afterA.Position.TileX, afterA.Position.TileY, destA.X, destA.Y)
                    < TileDist(startA.TileX, startA.TileY, destA.X, destA.Y));
        Assert.True(TileDist(afterB.Position.TileX, afterB.Position.TileY, destB.X, destB.Y)
                    < TileDist(startB.TileX, startB.TileY, destB.X, destB.Y));
        Assert.True(TileDist(afterA.Position.TileX, afterA.Position.TileY, destA.X, destA.Y)
                    < TileDist(afterA.Position.TileX, afterA.Position.TileY, destB.X, destB.Y));
        Assert.True(TileDist(afterB.Position.TileX, afterB.Position.TileY, destB.X, destB.Y)
                    < TileDist(afterB.Position.TileX, afterB.Position.TileY, destA.X, destA.Y));
    }

    [Fact]
    public void Mover_PassesIdleUnit_WithoutJittering() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 8);
        Assert.True(corridor.HasValue, "need a walkable line for the blocker test");
        var (sx, sy, bx, by, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var mover = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        var idle = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(bx, by), infantry.Hp);
        idle.Order = UnitOrder.Idle;
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = mover.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        var startDist = TileDist(sx, sy, dx, dy);
        var lastDist = startDist;
        var oscillated = 0;
        for (var i = 0; i < 80; i++) {
            sim.Step();
            var now = sim.Units.Get(mover.Id)!;
            var dist = TileDist(now.Position.TileX, now.Position.TileY, dx, dy);
            if (dist > lastDist) {
                oscillated++;
            }

            lastDist = dist;
        }

        var after = sim.Units.Get(mover.Id)!;
        var blocker = sim.Units.Get(idle.Id)!;
        Assert.True(
            TileDist(after.Position.TileX, after.Position.TileY, dx, dy) < startDist,
            "mover should close on the destination past the idle unit");
        Assert.True(
            TileDist(blocker.Position.TileX, blocker.Position.TileY, bx, by) <= 3,
            "idle unit should stay nearby after opening a lane");
        Assert.True(oscillated < 12, $"mover reversed too often ({oscillated}) — still jittering");
    }

    [Fact]
    public void IdleYielder_PlaysWalkWhileSteppingAside() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 8);
        Assert.True(corridor.HasValue);
        var (sx, sy, bx, by, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var mover = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        var idle = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(bx, by), infantry.Hp);
        idle.Order = UnitOrder.Idle;
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = mover.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        var walked = false;
        for (var i = 0; i < 40; i++) {
            sim.Step();
            walked |= sim.Units.Get(idle.Id)!.Moving;
        }

        Assert.True(walked, "idle unit should play a walk while stepping aside");
    }

    [Fact]
    public void GiveWay_IsFasterThanANormalWalk() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 8);
        Assert.True(corridor.HasValue);
        var (sx, sy, _, _, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var walk = pack.Registry.Unit(infantry.DefId).MoveSpeed;
        var origin = FixedVector2.FromTile(sx, sy);
        var mover = sim.Units.Create(0, infantry.DefId, origin, infantry.Hp);
        var idle = sim.Units.Create(0, infantry.DefId, origin, infantry.Hp);
        idle.Order = UnitOrder.Idle;
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = mover.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        long peakIdle = 0;
        var prevIdle = idle.Position;
        for (var i = 0; i < 6; i++) {
            sim.Step();
            var nowIdle = sim.Units.Get(idle.Id)!.Position;
            peakIdle = Math.Max(peakIdle, IntegerDist(prevIdle, nowIdle));
            prevIdle = nowIdle;
        }

        Assert.True(peakIdle > 0, "idle unit should step aside");
        Assert.True(
            peakIdle >= walk,
            $"give-way step ({peakIdle}) should be at least a normal walk ({walk})");
    }

    [Fact]
    public void MoverPastStationary_DoesNotOrbit() {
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
        var corridor = FindStraightCorridor(sim, 10);
        Assert.True(corridor.HasValue);
        var (sx, sy, bx, by, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var enemyDef = pack.Registry.UnitsFor(FactionId.ACF).First(u => !u.CanHarvest);
        var parked = sim.Units.Create(1, enemyDef.Id, FixedVector2.FromTile(bx, by), enemyDef.HitPoints);
        parked.Order = UnitOrder.Idle;
        var mover = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        var start = mover.Position;
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = mover.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        long pathLen = 0;
        var prev = start;
        for (var i = 0; i < 80; i++) {
            sim.Step();
            var now = sim.Units.Get(mover.Id)!.Position;
            pathLen += IntegerDist(prev, now);
            prev = now;
        }

        var after = sim.Units.Get(mover.Id)!;
        var parkedNow = sim.Units.Get(parked.Id)!;
        var net = IntegerDist(start, after.Position);
        Assert.True(net > 256, "mover should make net progress past a parked body");
        Assert.True(
            pathLen < net * 3 + 512,
            $"mover orbited a stationary unit (path {pathLen} vs net {net})");
        Assert.True(
            (parkedNow.Position - FixedVector2.FromTile(bx, by)).LengthSquared < 96L * 96,
            "parked unit should stay put");
    }

    [Fact]
    public void IdleAroundStationaryMover_DoesNotKeepOrbiting() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 8);
        Assert.True(corridor.HasValue);
        var (sx, sy, bx, by, _, _) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var parked = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        parked.Order = UnitOrder.Move;
        parked.Goal = parked.Position;
        parked.Moving = false;
        var idle = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        idle.Order = UnitOrder.Idle;
        for (var i = 0; i < 16; i++) {
            sim.Step();
        }

        var holdIdle = sim.Units.Get(idle.Id)!.Position;
        var holdParked = sim.Units.Get(parked.Id)!.Position;
        for (var i = 0; i < 24; i++) {
            sim.Step();
        }

        var settledIdle = sim.Units.Get(idle.Id)!;
        var settledParked = sim.Units.Get(parked.Id)!;
        Assert.True(
            (settledIdle.Position - holdIdle).LengthSquared < 96L * 96
            && (settledParked.Position - holdParked).LengthSquared < 96L * 96,
            "idle troops should not keep orbiting a stationary body");
    }

    private static long IntegerDist(FixedVector2 a, FixedVector2 b) {
        var dx = (long)a.X - b.X;
        var dy = (long)a.Y - b.Y;
        return (long)FixedVector2.IntegerSqrt(dx * dx + dy * dy);
    }

    [Fact]
    public void OverlappedIdle_SeparatesWithoutOrbiting() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var open = FindStraightCorridor(sim, 8);
        Assert.True(open.HasValue);
        var (sx, sy, _, _, _, _) = open!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var stacked = FixedVector2.FromTile(sx, sy);
        var a = sim.Units.Create(0, infantry.DefId, stacked, infantry.Hp);
        var b = sim.Units.Create(0, infantry.DefId, stacked, infantry.Hp);
        a.Order = UnitOrder.Idle;
        b.Order = UnitOrder.Idle;
        for (var i = 0; i < 16; i++) {
            sim.Step();
        }

        var settledA = sim.Units.Get(a.Id)!;
        var settledB = sim.Units.Get(b.Id)!;
        Assert.True((settledA.Position - settledB.Position).LengthSquared >= 200L * 200, "idle overlap should unstick");
        var holdA = settledA.Position;
        var holdB = settledB.Position;
        for (var i = 0; i < 24; i++) {
            sim.Step();
        }

        settledA = sim.Units.Get(a.Id)!;
        settledB = sim.Units.Get(b.Id)!;
        Assert.True(
            (settledA.Position - holdA).LengthSquared < 96L * 96
            && (settledB.Position - holdB).LengthSquared < 96L * 96,
            "idle units should not keep orbiting after they have separated");
    }

    [Fact]
    public void OverlappedMovers_UnstickAndFollowNewOrders() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var open = FindStraightCorridor(sim, 10);
        Assert.True(open.HasValue);
        var (sx, sy, _, _, dx, dy) = open!.Value;
        var stacked = FixedVector2.FromTile(sx, sy);
        var a = sim.Units.Create(0, infantry.DefId, stacked, infantry.Hp);
        var b = sim.Units.Create(0, infantry.DefId, stacked, infantry.Hp);
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = a.Id, Destination = FixedVector2.FromTile(dx, dy) });
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = b.Id, Destination = FixedVector2.FromTile(dx, sy) });
        for (var i = 0; i < 8; i++) {
            sim.Step();
        }

        var afterA = sim.Units.Get(a.Id)!;
        var afterB = sim.Units.Get(b.Id)!;
        var apart = afterA.Position - afterB.Position;
        Assert.True(apart.LengthSquared >= 200L * 200, "stacked movers should unstick");
        var startA = TileDist(afterA.Position.TileX, afterA.Position.TileY, dx, dy);
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = a.Id, Destination = FixedVector2.FromTile(dx, dy) });
        for (var i = 0; i < 40; i++) {
            sim.Step();
        }

        afterA = sim.Units.Get(a.Id)!;
        Assert.True(
            TileDist(afterA.Position.TileX, afterA.Position.TileY, dx, dy) < startA,
            "unstuck mover should still follow a new move order");
    }

    [Fact]
    public void IdleCrowd_OpensLaneForMover() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 14);
        Assert.True(corridor.HasValue, "need open ground for the crowd give-way test");
        var (sx, sy, _, _, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var origin = FixedVector2.FromTile(sx, sy);
        const int spacing = 360;
        const int half = 2;
        UnitState? mover = null;
        for (var gy = -half; gy <= half; gy++) {
            for (var gx = -half; gx <= half; gx++) {
                var unit = sim.Units.Create(
                    0,
                    infantry.DefId,
                    new FixedVector2(origin.X + gx * spacing, origin.Y + gy * spacing),
                    infantry.Hp);
                if (gx == 0 && gy == 0) {
                    mover = unit;
                } else {
                    unit.Order = UnitOrder.Idle;
                }
            }
        }

        Assert.NotNull(mover);
        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = mover!.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        var startDist = TileDist(sx, sy, dx, dy);
        for (var i = 0; i < 90; i++) {
            sim.Step();
        }

        var after = sim.Units.Get(mover.Id)!;
        Assert.True(
            TileDist(after.Position.TileX, after.Position.TileY, dx, dy) < startDist,
            "a soldier in the middle of an idle crowd should still close on its destination");
    }

    [Fact]
    public void BlockedStandTile_RestsAndStopsSpinning() {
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
        var corridor = FindStraightCorridor(sim, 8);
        Assert.True(corridor.HasValue);
        var (sx, sy, _, _, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var enemyDef = pack.Registry.UnitsFor(FactionId.ACF).First(u => !u.CanHarvest);
        var parked = sim.Units.Create(1, enemyDef.Id, FixedVector2.FromTile(dx, dy), enemyDef.HitPoints);
        parked.Order = UnitOrder.Idle;
        var mover = sim.Units.Create(0, infantry.DefId, FixedVector2.FromTile(sx, sy), infantry.Hp);
        sim.Enqueue(new GameCommand {
            Type = CommandType.FormUp,
            PlayerId = 0,
            Source = mover.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        for (var i = 0; i < 90; i++) {
            sim.Step();
        }

        var after = sim.Units.Get(mover.Id)!;
        Assert.Equal(UnitOrder.Idle, after.Order);
        Assert.True(
            FormationMotion.NearStand(after),
            "blocked mover should rest near the stand tile, not wander off");
        var facing = after.Facing;
        var flips = 0;
        for (var i = 0; i < 24; i++) {
            sim.Step();
            var now = sim.Units.Get(mover.Id)!;
            if (now.Facing != facing) {
                flips++;
                facing = now.Facing;
            }
        }

        Assert.True(flips <= 2, $"resting unit kept spinning ({flips} facing changes)");
    }

    [Fact]
    public void CrowdedGroupMove_AllUnitsRestWithoutSpinning() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 10);
        Assert.True(corridor.HasValue);
        var (sx, sy, _, _, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var origin = FixedVector2.FromTile(sx, sy);
        var dest = FixedVector2.FromTile(dx, dy);
        var ids = new List<int>();
        for (var i = 0; i < 16; i++) {
            var unit = sim.Units.Create(0, infantry.DefId, origin, infantry.Hp);
            ids.Add(unit.Id.Value);
            sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = unit.Id, Destination = dest });
        }

        for (var i = 0; i < 120; i++) {
            sim.Step();
        }

        var movers = ids.Select(id => sim.Units.Get(new EntityId(id))!).ToList();
        Assert.All(movers, u => Assert.Equal(UnitOrder.Idle, u.Order));
        var facings = movers.ToDictionary(u => u.Id.Value, u => u.Facing);
        var flips = 0;
        for (var i = 0; i < 24; i++) {
            sim.Step();
            foreach (var unit in movers) {
                var now = sim.Units.Get(unit.Id)!;
                if (now.Facing != facings[now.Id.Value]) {
                    flips++;
                    facings[now.Id.Value] = now.Facing;
                }
            }
        }

        Assert.True(flips <= 4, $"crowd kept spinning after rest ({flips} facing changes)");
    }

    [Fact]
    public void TankClump_ShortMove_StopsSpinning() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = new MapDef { Id = "tank-clump", Width = 48, Height = 48 };
        map.Spawns.Add(new MapSpawnDef { Slot = 0, X = 2, Y = 2 });
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        const int n = 6;
        const int spacing = FixedVector2.UnitsPerTile;
        var origin = FixedVector2.FromTile(16, 16);
        var dest = FixedVector2.FromTile(16, 18);
        var tanks = new List<UnitState>();
        for (var gy = 0; gy < n; gy++) {
            for (var gx = 0; gx < n; gx++) {
                var unit = sim.Units.Create(
                    0,
                    "naaf_sentinel_tank",
                    new FixedVector2(origin.X + gx * spacing, origin.Y + gy * spacing),
                    800);
                tanks.Add(unit);
                sim.Enqueue(new GameCommand {
                    Type = CommandType.Move,
                    PlayerId = 0,
                    Source = unit.Id,
                    Destination = dest
                });
            }
        }

        for (var i = 0; i < 80; i++) {
            sim.Step();
        }

        Assert.All(tanks, u => Assert.Equal(UnitOrder.Idle, sim.Units.Get(u.Id)!.Order));
        var facings = tanks.ToDictionary(u => u.Id.Value, u => sim.Units.Get(u.Id)!.Facing);
        var flips = 0;
        for (var i = 0; i < 24; i++) {
            sim.Step();
            foreach (var tank in tanks) {
                var now = sim.Units.Get(tank.Id)!;
                if (now.Facing != facings[now.Id.Value]) {
                    flips++;
                    facings[now.Id.Value] = now.Facing;
                }
            }
        }

        Assert.True(flips <= 4, $"tanks kept spinning after a short crowded move ({flips} facing changes)");
    }

    [Fact]
    public void IdleRing_GivesWayToHarvester() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var corridor = FindStraightCorridor(sim, 12);
        Assert.True(corridor.HasValue, "need open ground for the harvester cage test");
        var (sx, sy, _, _, dx, dy) = corridor!.Value;
        var infantry = sim.Units.Alive.First(u => u.PlayerId == 0 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var harvDef = pack.Registry.UnitsFor(FactionId.NAAF).First(u => u.CanHarvest);
        var origin = FixedVector2.FromTile(sx, sy);
        var miner = sim.Units.Create(0, harvDef.Id, origin, harvDef.HitPoints);
        foreach (var (ox, oy) in new (int X, int Y)[] {
            (400, 0), (-400, 0), (0, 400), (0, -400),
            (280, 280), (-280, 280), (280, -280), (-280, -280)
        }) {
            var blocker = sim.Units.Create(
                0,
                infantry.DefId,
                new FixedVector2(origin.X + ox, origin.Y + oy),
                infantry.Hp);
            blocker.Order = UnitOrder.Idle;
        }

        sim.Enqueue(new GameCommand {
            Type = CommandType.Move,
            PlayerId = 0,
            Source = miner.Id,
            Destination = FixedVector2.FromTile(dx, dy)
        });
        var startDist = TileDist(sx, sy, dx, dy);
        for (var i = 0; i < 90; i++) {
            sim.Step();
        }

        var after = sim.Units.Get(miner.Id)!;
        Assert.True(
            TileDist(after.Position.TileX, after.Position.TileY, dx, dy) < startDist,
            "harvester boxed by idle infantry should still close on its destination");
    }

    [Fact]
    public void Ai_MovesTowardHumanHq() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = true,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1, Difficulty = AiDifficulty.Ruthless }
            ]
        });
        var playerHq = sim.Buildings.FindHq(0);
        Assert.NotNull(playerHq);
        var ai = sim.Units.Alive.First(u => u.PlayerId == 1 && !pack.Registry.Unit(u.DefId).CanHarvest);
        var start = TileDist(ai.Position.TileX, ai.Position.TileY, playerHq!.TileX, playerHq.TileY);
        for (var i = 0; i < 50; i++) {
            sim.Step();
        }

        var now = sim.Units.Alive
            .Where(u => u.PlayerId == 1 && !pack.Registry.Unit(u.DefId).CanHarvest)
            .Select(u => TileDist(u.Position.TileX, u.Position.TileY, playerHq.TileX, playerHq.TileY))
            .DefaultIfEmpty(start)
            .Min();
        Assert.True(now < start, $"AI infantry stayed put ({now} vs start {start})");
    }

    private static int CountInfantry(Simulation sim, T1InvRec.Data.Loading.DefinitionRegistry data, int playerId) {
        return sim.Units.Alive.Count(u => u.PlayerId == playerId && data.Unit(u.DefId).Category == "infantry");
    }

    private static int TileDist(int ax, int ay, int bx, int by) {
        return Math.Abs(ax - bx) + Math.Abs(ay - by);
    }

    private static (int X, int Y) WalkableToward(Simulation sim, int fromX, int fromY, int dx, int dy, int steps) {
        var x = fromX;
        var y = fromY;
        var last = (fromX, fromY);
        var gained = 0;
        for (var i = 0; i < 64; i++) {
            x += dx;
            y += dy;
            if (!sim.PathGrid.IsWalkable(x, y)) {
                continue;
            }

            last = (x, y);
            gained++;
            if (gained >= steps) {
                return last;
            }
        }

        return last;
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

    private static (int Sx, int Sy, int Bx, int By, int Dx, int Dy)? FindStraightCorridor(Simulation sim, int length) {
        var occupied = sim.Units.Alive
            .Select(u => (u.Position.TileX, u.Position.TileY))
            .ToHashSet();
        foreach (var building in sim.Buildings.Alive) {
            for (var dy = 0; dy < Math.Max(1, building.FootprintH); dy++) {
                for (var dx = 0; dx < Math.Max(1, building.FootprintW); dx++) {
                    occupied.Add((building.TileX + dx, building.TileY + dy));
                }
            }
        }

        for (var y = 2; y < sim.Map.Height - 2; y++) {
            for (var x = 2; x < sim.Map.Width - length - 2; x++) {
                var ok = true;
                for (var i = 0; i < length; i++) {
                    var tx = x + i;
                    if (!sim.PathGrid.IsWalkable(tx, y) || occupied.Contains((tx, y))) {
                        ok = false;
                        break;
                    }

                    if (!sim.PathGrid.IsWalkable(tx, y - 1) && !sim.PathGrid.IsWalkable(tx, y + 1)) {
                        ok = false;
                        break;
                    }
                }

                if (ok) {
                    return (x, y, x + 3, y, x + length - 1, y);
                }
            }
        }

        return null;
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
