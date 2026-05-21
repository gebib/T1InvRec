using Microsoft.Xna.Framework;
using T1InvRec.Render.Shaders;

namespace T1InvRec.Tests.Render;

public sealed class DayNightCycleTests {
    [Fact]
    public void MidnightAmbient_IsNotNearBlack() {
        var cycle = new DayNightCycle();
        cycle.FreezeAtHour(0);
        Assert.True(cycle.Ambient.R >= 80);
        Assert.True(cycle.Ambient.G >= 90);
        Assert.True(cycle.Ambient.B >= 140);
    }

    [Fact]
    public void Albedo_NightKeepsMostOfTheArt() {
        var cycle = new DayNightCycle();
        cycle.FreezeAtHour(0);
        var lit = DayNightCycle.Albedo(cycle.Ambient);
        Assert.True(lit.R > 180);
        Assert.True(lit.B > 190);
    }
}
