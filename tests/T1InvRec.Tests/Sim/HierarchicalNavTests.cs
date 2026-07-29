using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class HierarchicalNavTests {
    private static PathGrid WalledGrid() {
        var map = new MapDef { Id = "wall", Width = 24, Height = 16 };
        map.WaterRects.Add(new MapRectDef { X = 8, Y = 0, W = 1, H = 15 });
        return new PathGrid(map);
    }

    [Fact]
    public void RegionGraph_ConnectsAroundWall() {
        var grid = WalledGrid();
        var regions = new RegionGraph();
        regions.Build(grid);
        Assert.True(regions.Count >= 6);
        var path = regions.FindPath(2, 2, 20, 2);
        Assert.NotEmpty(path);
        Assert.NotEqual(regions.IdOf(2, 2), regions.IdOf(20, 2));
        Assert.Contains(regions.IdOf(2, 2), path);
        Assert.Contains(regions.IdOf(20, 2), path);
    }

    [Fact]
    public void TiledFlow_SharesFieldForSameClick() {
        var grid = WalledGrid();
        var regions = new RegionGraph();
        regions.Build(grid);
        var path = regions.FindPath(2, 2, 20, 2);
        var fields = new TiledFlowFields();
        var a = fields.For(grid, regions, path, 2, 2, 20, 2);
        var b = fields.For(grid, regions, path, 3, 2, 20, 2);
        Assert.Same(a, b);
    }

    [Fact]
    public void TiledFlow_LeadsToPortalOrGoal() {
        var grid = WalledGrid();
        var regions = new RegionGraph();
        regions.Build(grid);
        var path = regions.FindPath(2, 2, 20, 2);
        var fields = new TiledFlowFields();
        var field = fields.For(grid, regions, path, 2, 2, 20, 2);
        Assert.True(field.Ready);
        Assert.True(field.TryNext(grid, 2, 2, null, out var nx, out var ny));
        Assert.True(field.Cost(nx, ny) < field.Cost(2, 2));
        Assert.False(nx == 8 && ny < 15);
    }

    [Fact]
    public void PathGrid_ClearLine_StopsAtWall() {
        var grid = WalledGrid();
        Assert.True(grid.ClearLine(2, 2, 6, 2));
        Assert.False(grid.ClearLine(2, 2, 20, 2));
        Assert.True(grid.ClearLine(2, 2, 2, 10));
    }

    [Fact]
    public void FormationMotion_NextStepOpen_FalseWhenCornerBlocked() {
        var grid = WalledGrid();
        var unit = new UnitState {
            DefId = "naaf_ranger_squad",
            Position = FixedVector2.FromTile(7, 5),
            Goal = FixedVector2.FromTile(20, 5)
        };
        Assert.False(FormationMotion.NextStepOpen(grid, unit));
        unit.Position = FixedVector2.FromTile(2, 2);
        unit.Goal = FixedVector2.FromTile(6, 2);
        Assert.True(FormationMotion.NextStepOpen(grid, unit));
    }

    [Fact]
    public void GoalSlots_Near_KeepsLeftAndRight() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 32, Height = 32 });
        var reserved = new HashSet<long>();
        var left = GoalSlots.Near(grid, reserved, 8, 20, 10, 20);
        var right = GoalSlots.Near(grid, reserved, 12, 20, 10, 20);
        Assert.True(left.TileX < right.TileX, $"left {left.TileX} right {right.TileX}");
    }

    [Fact]
    public void FlowField_Bounded_IgnoresOutside() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 16, Height = 16 });
        var field = new FlowField();
        field.Build(grid, 3, 3, 0, 0, 8, 8);
        Assert.True(field.Ready);
        Assert.True(field.Cost(2, 2) < int.MaxValue);
        Assert.Equal(int.MaxValue, field.Cost(12, 12));
    }

    [Fact]
    public void FormationMotion_PeelsToGoalWhenClose() {
        var unit = new UnitState {
            DefId = "naaf_ranger_squad",
            Position = FixedVector2.FromTile(4, 4),
            Goal = FixedVector2.FromTile(4, 5),
            FormationOffset = new FixedVector2(256, 0)
        };
        Assert.False(FormationMotion.FarFromGoal(unit));
        Assert.Equal(unit.Goal, FormationMotion.Follow(unit, FixedVector2.FromTile(6, 6)));
    }

    [Fact]
    public void FormationMotion_FollowsFlowWhenFar() {
        var unit = new UnitState {
            DefId = "naaf_ranger_squad",
            Position = FixedVector2.FromTile(0, 0),
            Goal = FixedVector2.FromTile(10, 10),
            NavAnchor = FixedVector2.FromTile(10, 10),
            FormationOffset = new FixedVector2(256, 0)
        };
        Assert.True(FormationMotion.FarFromGoal(unit));
        var next = FixedVector2.FromTile(1, 0);
        Assert.Equal(next, FormationMotion.Follow(unit, next));
    }

    [Fact]
    public void FormationMotion_PeelSticksAfterLeavingClick() {
        var unit = new UnitState {
            DefId = "naaf_ranger_squad",
            Position = FixedVector2.FromTile(10, 10),
            Goal = FixedVector2.FromTile(16, 10),
            NavAnchor = FixedVector2.FromTile(10, 10)
        };
        var flow = FixedVector2.FromTile(9, 10);
        Assert.Equal(unit.Goal, FormationMotion.Follow(unit, flow));
        Assert.True(unit.Peeling);
        unit.Position = FixedVector2.FromTile(4, 10);
        Assert.Equal(unit.Goal, FormationMotion.Follow(unit, flow));
    }

    [Fact]
    public void FormationMotion_ShouldRest_WhenStuckNearStand() {
        var goal = FixedVector2.FromTile(4, 4);
        var unit = new UnitState {
            DefId = "naaf_ranger_squad",
            Position = goal + new FixedVector2(400, 0),
            Goal = goal,
            Peeling = true,
            NoProgressTicks = FormationMotion.NoProgressSettle
        };
        Assert.True(FormationMotion.NearStand(unit));
        Assert.False(FormationMotion.Arrived(unit, CollisionBody.InfantryRadius));
        Assert.True(FormationMotion.ShouldRest(unit, CollisionBody.InfantryRadius));
        unit.NoProgressTicks = 0;
        Assert.False(FormationMotion.ShouldRest(unit, CollisionBody.InfantryRadius));
        unit.Position = FixedVector2.FromTile(0, 0);
        unit.NoProgressTicks = FormationMotion.NoProgressSettle;
        Assert.False(FormationMotion.NearStand(unit));
        Assert.False(FormationMotion.ShouldRest(unit, CollisionBody.InfantryRadius));
        unit.ReverseTicks = FormationMotion.ReverseSettle;
        Assert.True(FormationMotion.ShouldRest(unit, CollisionBody.InfantryRadius));
    }

    [Fact]
    public void FormationMotion_ReversedStep_DetectsHeadingFlip() {
        Assert.False(FormationMotion.ReversedStep(10, 0, 0, 0));
        Assert.False(FormationMotion.ReversedStep(10, 0, 10, 0));
        Assert.True(FormationMotion.ReversedStep(-10, 0, 10, 0));
        Assert.True(FormationMotion.ReversedStep(0, 10, 0, -8));
    }

    [Fact]
    public void Units_WalkAroundWallToGoal() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = new MapDef { Id = "wall-nav", Width = 24, Height = 16 };
        map.WaterRects.Add(new MapRectDef { X = 8, Y = 0, W = 1, H = 12 });
        map.Spawns.Add(new MapSpawnDef { Slot = 0, X = 1, Y = 1 });
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var a = sim.Units.Create(0, "naaf_ranger_squad", FixedVector2.FromTile(5, 5), 80);
        var dest = FixedVector2.FromTile(20, 5);
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = a.Id, Destination = dest });
        for (var i = 0; i < 2000; i++) {
            sim.Step();
            if (a.Order == UnitOrder.Idle) {
                break;
            }
        }

        Assert.True(a.Goal.TileX >= 18, $"goal {a.Goal.TileX},{a.Goal.TileY}");
        Assert.True(
            Math.Abs(a.Position.TileX - a.Goal.TileX) <= 2
            && Math.Abs(a.Position.TileY - a.Goal.TileY) <= 2,
            $"a at {a.Position.TileX},{a.Position.TileY} goal {a.Goal.TileX},{a.Goal.TileY} {a.Order}");
    }

    [Fact]
    public void GroupMove_KeepsRelativeOrderOnOpenGround() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = new MapDef { Id = "open-nav", Width = 48, Height = 48 };
        map.Spawns.Add(new MapSpawnDef { Slot = 0, X = 2, Y = 2 });
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        var left = sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(12, 12), 800);
        var right = sim.Units.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(18, 12), 800);
        var dest = FixedVector2.FromTile(15, 30);
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = left.Id, Destination = dest });
        sim.Enqueue(new GameCommand { Type = CommandType.Move, PlayerId = 0, Source = right.Id, Destination = dest });
        sim.Step();
        Assert.True(left.Goal.TileX < right.Goal.TileX, $"goals {left.Goal.TileX},{left.Goal.TileY} vs {right.Goal.TileX},{right.Goal.TileY}");
        for (var i = 0; i < 80; i++) {
            sim.Step();
        }

        Assert.True(
            left.Position.TileX < right.Position.TileX,
            $"order flipped: left {left.Position.TileX},{left.Position.TileY} right {right.Position.TileX},{right.Position.TileY}");
    }
}
