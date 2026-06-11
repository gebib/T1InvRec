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
}
