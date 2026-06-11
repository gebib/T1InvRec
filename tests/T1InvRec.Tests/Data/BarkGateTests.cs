using T1InvRec.Data.Prefs;

namespace T1InvRec.Tests.Data;

public sealed class BarkGateTests {
    [Fact]
    public void RapidOrders_PlayOnceUntilTheGapElapses() {
        var gate = new BarkGate();
        Assert.True(gate.TryOrder(50));
        Assert.False(gate.TryOrder(50));
        Assert.False(gate.TryOrder(50));
        gate.Tick(BarkGate.OrderGapSeconds * 0.5f);
        Assert.False(gate.TryOrder(50));
        gate.Tick(BarkGate.OrderGapSeconds);
        Assert.True(gate.TryOrder(50));
    }

    [Fact]
    public void SelectAndOrder_UseSeparateLocks() {
        var gate = new BarkGate();
        Assert.True(gate.TrySelect(50));
        Assert.True(gate.TryOrder(50));
        Assert.False(gate.TrySelect(50));
        Assert.False(gate.TryOrder(50));
    }

    [Fact]
    public void FrequencyZero_NeverSpeaks() {
        var gate = new BarkGate();
        Assert.False(gate.TryOrder(0));
        Assert.False(gate.TrySelect(0));
    }
}
