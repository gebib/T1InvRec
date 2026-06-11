using T1InvRec.Data.Prefs;

namespace T1InvRec.Tests.Data;

public sealed class WorldSfxHearTests {
    private const int W = 1920;
    private const int H = 1080;

    [Fact]
    public void Center_IsFullVolume() {
        Assert.Equal(1f, WorldSfxHear.Gain(W / 2f, H / 2f, W, H), 3);
        Assert.True(WorldSfxHear.InRange(W / 2f, H / 2f, W, H));
    }

    [Fact]
    public void FrameEdge_StaysLoud() {
        var edge = WorldSfxHear.Gain(0, H / 2f, W, H);
        Assert.Equal(WorldSfxHear.EdgeGain, edge, 2);
        Assert.True(edge > 0.85f);
    }

    [Fact]
    public void JustOffScreen_DoesNotMute() {
        var justLeft = WorldSfxHear.Gain(-80, H / 2f, W, H);
        Assert.True(justLeft > 0.7f, $"just off-frame should stay loud, got {justLeft}");
        Assert.True(WorldSfxHear.InRange(-80, H / 2f, W, H));
    }

    [Fact]
    public void OneViewportAway_StillAudible() {
        var left = WorldSfxHear.Gain(-W, H / 2f, W, H);
        Assert.True(left > 0.15f, $"one screen off should still play, got {left}");
        Assert.True(WorldSfxHear.InRange(-W, H / 2f, W, H));
    }

    [Fact]
    public void FarAway_Mutes() {
        Assert.Equal(0f, WorldSfxHear.Gain(-W * 8, H / 2f, W, H), 3);
        Assert.False(WorldSfxHear.InRange(-W * 8, H / 2f, W, H));
    }

    [Fact]
    public void Pan_SoftAtEdge_HardOffScreen() {
        var edge = Math.Abs(WorldSfxHear.Pan(0, W));
        var off = Math.Abs(WorldSfxHear.Pan(-W, W));
        Assert.InRange(edge, 0.55f, 0.85f);
        Assert.True(off > edge);
        Assert.InRange(off, 0.85f, 1.0001f);
    }

    [Fact]
    public void Center_NoMuffle() {
        Assert.Equal(0f, WorldSfxHear.Muffle(W / 2f, H / 2f, W, H), 3);
    }

    [Fact]
    public void FrameEdge_SlightMuffle() {
        var edge = WorldSfxHear.Muffle(0, H / 2f, W, H);
        Assert.InRange(edge, 0.04f, 0.12f);
        Assert.True(edge < WorldSfxHear.MaxMuffle);
    }

    [Fact]
    public void Far_MoreMuffle_Capped() {
        var edge = WorldSfxHear.Muffle(0, H / 2f, W, H);
        var far = WorldSfxHear.Muffle(-W * 3, H / 2f, W, H);
        Assert.True(far > edge, $"far {far} should exceed edge {edge}");
        Assert.True(far <= WorldSfxHear.MaxMuffle + 0.0001f);
    }
}
