using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiFitTests {
    [Fact]
    public void ContentWidth_GrowsToTextAndKeepsMinimum() {
        Assert.Equal(120, UiFit.ContentWidth(120, 40, 16));
        Assert.Equal(92, UiFit.ContentWidth(80, 60, 16));
        Assert.Equal(128, UiFit.ContentWidth(80, 60, 16, extra: 36));
    }

    [Fact]
    public void PackRow_KeepsDesignedGapsWhenWidthsGrow() {
        var slots = new[] {
            new Rectangle(64, 168, 200, 40),
            new Rectangle(272, 168, 200, 40),
            new Rectangle(480, 168, 220, 40)
        };
        Assert.Equal(8, UiFit.Gap(slots[0], slots[1]));
        Assert.Equal(8, UiFit.Gap(slots[1], slots[2]));

        var packed = UiFit.PackRow(slots, [260, 240, 300]);
        Assert.Equal(64, packed[0].X);
        Assert.Equal(260, packed[0].Width);
        Assert.Equal(8, UiFit.Gap(packed[0], packed[1]));
        Assert.Equal(8, UiFit.Gap(packed[1], packed[2]));
        Assert.Equal(240, packed[1].Width);
        Assert.Equal(300, packed[2].Width);
        Assert.True(packed[0].Right <= packed[1].X);
        Assert.True(packed[1].Right <= packed[2].X);
    }

    [Fact]
    public void FitInSlot_CentersGrownWidthOnOriginalSlot() {
        var slot = new Rectangle(800, 620, 320, 72);
        var fitted = UiFit.FitInSlot(slot, 400);
        Assert.Equal(400, fitted.Width);
        Assert.Equal(760, fitted.X);
        Assert.Equal(620, fitted.Y);
        Assert.Equal(slot.Center.X, fitted.Center.X);
    }
}
