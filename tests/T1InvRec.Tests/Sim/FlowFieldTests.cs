using T1InvRec.Data.Definitions;
using T1InvRec.Sim.Pathfinding;

namespace T1InvRec.Tests.Sim;

public sealed class FlowFieldTests {
    [Fact]
    public void Build_LeadsDownhillToGoal() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 12, Height = 12 });
        var field = new FlowField();
        field.Build(grid, 8, 8);
        Assert.True(field.Ready);
        Assert.Equal(0, field.Cost(8, 8));
        Assert.True(field.Cost(2, 2) < int.MaxValue);
        Assert.True(field.TryNext(grid, 2, 2, null, out var nx, out var ny));
        Assert.True(field.Cost(nx, ny) < field.Cost(2, 2));
    }

    [Fact]
    public void FindPath_GoesAroundExtraBlockedCell() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 8, Height = 5 });
        var path = new PathfindingSystem().FindPath(grid, 0, 2, 6, 2, (x, y) => x == 3 && y == 2);
        Assert.NotEmpty(path);
        Assert.DoesNotContain(path, p => p.TileX == 3 && p.TileY == 2);
        Assert.Equal(6, path[^1].TileX);
        Assert.Equal(2, path[^1].TileY);
    }

    [Fact]
    public void GoalSlots_AreUnique() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 16, Height = 16 });
        var reserved = new HashSet<long>();
        var a = GoalSlots.NextFree(grid, reserved, 5, 5);
        var b = GoalSlots.NextFree(grid, reserved, 5, 5);
        Assert.NotEqual((a.TileX, a.TileY), (b.TileX, b.TileY));
    }

    [Fact]
    public void GoalSlots_NearPreferred_IsCloserThanCluster() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 24, Height = 24 });
        var reserved = new HashSet<long>();
        var slot = GoalSlots.Near(grid, reserved, 14, 8, 8, 8);
        Assert.True(Math.Abs(slot.TileX - 14) <= 1);
        Assert.True(Math.Abs(slot.TileY - 8) <= 1);
    }
}
