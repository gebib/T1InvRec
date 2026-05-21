using T1InvRec.Render.Sprites;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Sim;

public sealed class UnitFacingTests {
    [Fact]
    public void FromDelta_MapsWorldAxesTo32Dirs() {
        Assert.Equal(0, UnitFacing.FromDelta(100, 0));
        Assert.Equal(8, UnitFacing.FromDelta(0, 100));
        Assert.Equal(16, UnitFacing.FromDelta(-100, 0));
        Assert.Equal(24, UnitFacing.FromDelta(0, -100));
        Assert.Equal(4, UnitFacing.FromDelta(100, 100));
    }

    [Fact]
    public void LodColumn_SnapsTo8And16() {
        Assert.Equal(0, UnitFacing.LodColumn(1, 8));
        Assert.Equal(8, UnitFacing.LodColumn(9, 8));
        Assert.Equal(2, UnitFacing.LodColumn(3, 16));
        Assert.Equal(7, UnitSpriteSheets.Column(7, 32));
        Assert.Equal(32, UnitSpriteSheets.LodDirs(1.2f, 20));
        Assert.Equal(8, UnitSpriteSheets.LodDirs(0.4f, 20));
        Assert.Equal(16, UnitSpriteSheets.LodDirs(0.7f, 20));
    }
}
