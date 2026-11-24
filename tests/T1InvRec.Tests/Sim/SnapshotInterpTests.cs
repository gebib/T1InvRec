using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Tests.Sim;

public sealed class SnapshotInterpTests {
    [Fact]
    public void Lerp_HitsEndpointsAndMidpoint() {
        Assert.Equal(10, SnapshotInterp.Lerp(10, 90, 0f));
        Assert.Equal(90, SnapshotInterp.Lerp(10, 90, 1f));
        Assert.Equal(50, SnapshotInterp.Lerp(10, 90, 0.5f));
    }

    [Fact]
    public void Blend_MovesUnitTowardNextTick() {
        var interp = new SnapshotInterp();
        var prev = Snap(new SnapshotUnit(new EntityId(1), 0, "u", 0, 0, 10, 10, 0, 0, true));
        var next = Snap(new SnapshotUnit(new EntityId(1), 0, "u", 100, 40, 10, 10, 0, 0, true));
        var mid = interp.Blend(prev, next, 0.5f).Units[0];
        Assert.Equal(50, mid.X);
        Assert.Equal(20, mid.Y);
        Assert.Equal(0, interp.Blend(prev, next, 0f).Units[0].X);
        Assert.Equal(100, interp.Blend(prev, next, 1f).Units[0].X);
    }

    [Fact]
    public void Blend_SnapsWhenTheJumpIsATeleport() {
        var interp = new SnapshotInterp();
        var prev = Snap(new SnapshotUnit(new EntityId(1), 0, "u", 0, 0, 10, 10, 0, 0, true));
        var next = Snap(new SnapshotUnit(new EntityId(1), 0, "u", 20_000, 0, 10, 10, 0, 0, true));
        Assert.Equal(20_000, interp.Blend(prev, next, 0.5f).Units[0].X);
    }

    [Fact]
    public void Blend_UsesCurrentPoseWhenTheUnitJustSpawned() {
        var interp = new SnapshotInterp();
        var prev = Snap();
        var next = Snap(new SnapshotUnit(new EntityId(7), 0, "u", 80, 12, 10, 10, 0, 0, true));
        var unit = interp.Blend(prev, next, 0.5f).Units[0];
        Assert.Equal(80, unit.X);
        Assert.Equal(12, unit.Y);
    }

    private static SimSnapshot Snap(params SnapshotUnit[] units) {
        return new SimSnapshot { MapId = "test", Units = units };
    }
}
