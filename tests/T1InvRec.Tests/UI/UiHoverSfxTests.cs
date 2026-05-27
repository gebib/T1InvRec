using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiHoverSfxTests {
    [Fact]
    public void SameControl_DoesNotReplayUntilAnotherIsHovered() {
        var sfx = new UiHoverSfx();
        var a = new object();
        var b = new object();
        Assert.True(sfx.ShouldPlay(a));
        Assert.False(sfx.ShouldPlay(a));
        Assert.False(sfx.ShouldPlay(a));
        Assert.True(sfx.ShouldPlay(b));
        Assert.False(sfx.ShouldPlay(b));
        Assert.True(sfx.ShouldPlay(a));
    }

    [Fact]
    public void LeavingToNothing_DoesNotClearLatch() {
        var sfx = new UiHoverSfx();
        var a = new object();
        Assert.True(sfx.ShouldPlay(a));
        Assert.False(sfx.ShouldPlay(null));
        Assert.False(sfx.ShouldPlay(a));
    }

    [Fact]
    public void Reset_AllowsSameControlAgain() {
        var sfx = new UiHoverSfx();
        var a = new object();
        Assert.True(sfx.ShouldPlay(a));
        sfx.Reset();
        Assert.True(sfx.ShouldPlay(a));
    }

    [Fact]
    public void AfterClick_NewControlUnderStillCursor_IsSilent() {
        var sfx = new UiHoverSfx();
        var clicked = new object();
        var nextScreen = new object();
        var at = new Point(400, 300);
        Assert.True(sfx.ShouldPlay(clicked, at));
        sfx.Reset();
        sfx.SuppressUntilPointerMoves(at);
        Assert.False(sfx.ShouldPlay(nextScreen, at));
        Assert.False(sfx.ShouldPlay(nextScreen, at + new Point(3, 0)));
        Assert.True(sfx.ShouldPlay(nextScreen, at + new Point(UiNav.PointerArmPixels, 0)));
        Assert.False(sfx.ShouldPlay(nextScreen, at + new Point(20, 0)));
    }
}
