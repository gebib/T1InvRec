using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class MinimapPickTests {
    [Fact]
    public void TileAt_MapsCorners() {
        Assert.Equal((0, 0), MinimapPick.TileAt(0f, 0f, 64, 48));
        Assert.Equal((63, 47), MinimapPick.TileAt(1f, 1f, 64, 48));
        Assert.Equal((32, 24), MinimapPick.TileAt(0.5f, 0.5f, 64, 48));
    }
}
