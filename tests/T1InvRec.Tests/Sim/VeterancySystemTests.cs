using T1InvRec.Sim.Combat;

namespace T1InvRec.Tests.Sim;

public sealed class VeterancySystemTests {
    [Fact]
    public void Rank_UsesGddThresholds() {
        Assert.Equal(0, VeterancySystem.Rank(0));
        Assert.Equal(0, VeterancySystem.Rank(99));
        Assert.Equal(1, VeterancySystem.Rank(100));
        Assert.Equal(2, VeterancySystem.Rank(250));
        Assert.Equal(3, VeterancySystem.Rank(500));
    }
}
