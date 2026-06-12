using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Widgets;

namespace T1InvRec.Tests.UI;

public sealed class UiScrollBarTests {
    [Fact]
    public void Hidden_WhenContentFits() {
        var bar = new UiScrollBar { Track = new Rectangle(0, 0, 12, 200) };
        var input = new UiInputSnapshot(Point.Zero, false);
        Assert.Equal(0, bar.Update(3, 16, 10, input, input));
        Assert.False(bar.Overflows);
        Assert.False(bar.Busy);
    }

    [Fact]
    public void Stays_WhenContentOverflows() {
        var bar = new UiScrollBar { Track = new Rectangle(0, 0, 12, 200) };
        var input = new UiInputSnapshot(Point.Zero, false);
        Assert.Equal(5, bar.Update(5, 10, 30, input, input));
        Assert.True(bar.Overflows);
    }
}
