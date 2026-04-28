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
    public void GoalSlots_AreUnique() {
        var grid = new PathGrid(new MapDef { Id = "t", Width = 16, Height = 16 });
        var reserved = new HashSet<long>();
        var a = GoalSlots.NextFree(grid, reserved, 5, 5);
        var b = GoalSlots.NextFree(grid, reserved, 5, 5);
        Assert.NotEqual((a.TileX, a.TileY), (b.TileX, b.TileY));
    }
}
