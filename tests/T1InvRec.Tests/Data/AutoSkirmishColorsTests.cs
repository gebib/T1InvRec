using T1InvRec.Data.Debug;
using T1InvRec.Data.Menus;

namespace T1InvRec.Tests.Data;

public sealed class AutoSkirmishColorsTests {
    [Fact]
    public void ApplyForLaunch_WalksPaletteAndKeepsColorsUnique() {
        var runtime = new DebugRuntimeState { AutoSkirmishCycleColorIndex = 0 };
        for (var launch = 0; launch < SlotPalette.Count; launch++) {
            var setup = MatchSetup.DefaultSkirmish();
            AutoSkirmishColors.ApplyForLaunch(setup, runtime);
            Assert.Equal(launch, setup.Slots[0].ColorIndex);
            Assert.Equal((launch + 1) % SlotPalette.Count, setup.Slots[1].ColorIndex);
            Assert.NotEqual(setup.Slots[0].ColorIndex, setup.Slots[1].ColorIndex);
            Assert.Equal((launch + 1) % SlotPalette.Count, runtime.AutoSkirmishCycleColorIndex);
        }

        Assert.Equal(0, runtime.AutoSkirmishCycleColorIndex);
    }

    [Fact]
    public void ApplyForLaunch_WrapsNegativeAndOversizedIndex() {
        var setup = MatchSetup.DefaultSkirmish();
        var runtime = new DebugRuntimeState { AutoSkirmishCycleColorIndex = -3 };
        AutoSkirmishColors.ApplyForLaunch(setup, runtime);
        Assert.Equal(5, setup.Slots[0].ColorIndex);
        Assert.Equal(6, setup.Slots[1].ColorIndex);
        Assert.Equal(6, runtime.AutoSkirmishCycleColorIndex);
    }

    [Fact]
    public void ApplyForLaunch_PinsColorWhenNotCycling() {
        var setup = MatchSetup.DefaultSkirmish();
        var runtime = new DebugRuntimeState {
            AutoSkirmishCycleColors = false,
            AutoSkirmishCycleColorIndex = 3
        };
        AutoSkirmishColors.ApplyForLaunch(setup, runtime);
        Assert.Equal(3, setup.Slots[0].ColorIndex);
        Assert.Equal(4, setup.Slots[1].ColorIndex);
        Assert.Equal(3, runtime.AutoSkirmishCycleColorIndex);

        AutoSkirmishColors.ApplyForLaunch(setup, runtime);
        Assert.Equal(3, runtime.AutoSkirmishCycleColorIndex);
        Assert.Equal("color 3 " + SlotPalette.Label(3), AutoSkirmishColors.Status(runtime));
    }

    [Fact]
    public void Status_NamesTheNextColor() {
        var runtime = new DebugRuntimeState { AutoSkirmishCycleColorIndex = 7 };
        Assert.Equal("color next 7 " + SlotPalette.Label(7), AutoSkirmishColors.Status(runtime));
    }
}
