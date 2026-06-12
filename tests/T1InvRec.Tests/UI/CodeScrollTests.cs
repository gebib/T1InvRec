using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class CodeScrollTests {
    [Fact]
    public void Track_SitsOnThePanelRightLikeTheTerminal() {
        var panel = new Rectangle(40, 80, 500, 400);
        var track = UiDraw.CodeScrollTrack(panel, 120, 360);
        Assert.Equal(panel.Right - UiDraw.CodeScrollInset - UiDraw.ScrollWidth, track.X);
        Assert.Equal(UiDraw.ScrollWidth, track.Width);
        Assert.Equal(120, track.Y);
        Assert.Equal(240, track.Height);
    }

    [Fact]
    public void Wheel_MovesThreeLinesPerNotch() {
        Assert.Equal(3, UiDraw.CodeScrollWheelLines);
        Assert.Equal(-1, UiNav.WheelSteps(new UiInputSnapshot(Point.Zero, false, WheelDelta: 120)));
        Assert.Equal(1, UiNav.WheelSteps(new UiInputSnapshot(Point.Zero, false, WheelDelta: -120)));
    }

    [Fact]
    public void VisibleRows_FloorsToWhatFits() {
        Assert.Equal(0, UiDraw.VisibleRows(0, 23f));
        Assert.Equal(0, UiDraw.VisibleRows(22, 23f));
        Assert.Equal(16, UiDraw.VisibleRows(368, 23f));
        Assert.Equal(16, UiDraw.VisibleRows(379, 22.3f));
    }

    [Fact]
    public void Overflows_OnlyWhenContentExceedsTheViewport() {
        Assert.False(UiDraw.Overflows(0, 16));
        Assert.False(UiDraw.Overflows(16, 16));
        Assert.False(UiDraw.Overflows(10, 16));
        Assert.False(UiDraw.Overflows(20, 0));
        Assert.True(UiDraw.Overflows(17, 16));
        Assert.Equal(0, UiDraw.CodeScrollGutter(overflow: false));
        Assert.Equal(UiDraw.ScrollWidth + UiDraw.CodeScrollInset, UiDraw.CodeScrollGutter(overflow: true));
    }

    [Fact]
    public void Thumb_IsAbsentWhenEverythingFits() {
        var track = new Rectangle(100, 40, 12, 200);
        Assert.False(UiDraw.TryScrollThumb(track, 0, 16, 16, out _));
        Assert.False(UiDraw.TryScrollThumb(track, 0, 16, 8, out _));
        Assert.True(UiDraw.TryScrollThumb(track, 0, 16, 20, out var thumb));
        Assert.True(thumb.Height < track.Height);
    }

    [Fact]
    public void Drag_MapsTheFullTrackOntoTheLineRange() {
        var track = new Rectangle(0, 100, 12, 200);
        Assert.True(UiDraw.TryScrollThumb(track, 0, 10, 30, out var thumb));
        var max = 20;
        Assert.Equal(0, UiDraw.OffsetFromThumbTop(track, thumb.Height, track.Y, max));
        Assert.Equal(max, UiDraw.OffsetFromThumbTop(track, thumb.Height, track.Bottom - thumb.Height, max));
        var mid = UiDraw.OffsetFromThumbTop(track, thumb.Height, track.Y + (track.Height - thumb.Height) / 2, max);
        Assert.InRange(mid, 8, 12);
    }
}
