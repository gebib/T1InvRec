using T1InvRec.Data.Debug;
using T1InvRec.Data.Layout;

namespace T1InvRec.Tests.Debug;

public sealed class GameWindowPlacementTests {
    [Fact]
    public void HasSize_RequiresDesignMinimum() {
        Assert.False(new GameWindowPlacement(0, 0, 800, 600).HasSize);
        Assert.True(new GameWindowPlacement(10, 20, LetterboxMath.DesignWidth, LetterboxMath.DesignHeight).HasSize);
    }

    [Fact]
    public void IsCustomSize_IgnoresImplicitHdDefault() {
        Assert.False(new GameWindowPlacement(0, 0, LetterboxMath.DesignWidth, LetterboxMath.DesignHeight).IsCustomSize);
        Assert.True(new GameWindowPlacement(0, 0, 2560, 1440).IsCustomSize);
        Assert.True(new GameWindowPlacement(0, 0, LetterboxMath.DesignWidth, LetterboxMath.DesignHeight, maximized: true).IsCustomSize);
    }

    [Fact]
    public void ClampToDesktop_KeepsTitleBarReachable() {
        var off = new GameWindowPlacement(-8000, -8000, 1920, 1080);
        var clamped = off.ClampToDesktop(2560, 1440);
        Assert.True(clamped.X + clamped.Width >= GameWindowPlacement.EdgeSlop);
        Assert.True(clamped.Y + clamped.Height >= GameWindowPlacement.EdgeSlop);
        Assert.True(clamped.X < 2560);
        Assert.True(clamped.Y < 1440);
    }

    [Fact]
    public void Describe_IncludesMaximized() {
        var box = new GameWindowPlacement(12, 34, 2560, 1440, maximized: true);
        Assert.Equal("2560x1440 @ 12,34 maximized", box.Describe());
    }
}
