using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Sim;

public sealed class CombatCooldownTests {
    [Fact]
    public void RollFireCooldown_VariesAroundBase() {
        var rng = new DeterministicRng(7);
        var seen = new HashSet<int>();
        for (var i = 0; i < 48; i++) {
            seen.Add(CombatSystem.RollFireCooldown(8, rng));
        }

        Assert.True(seen.Count >= 3);
        Assert.All(seen, wait => Assert.InRange(wait, 1, 16));
    }

    [Fact]
    public void RollFireCooldown_SameSeedSameSequence() {
        var a = new DeterministicRng(11);
        var b = new DeterministicRng(11);
        for (var i = 0; i < 16; i++) {
            Assert.Equal(CombatSystem.RollFireCooldown(8, a), CombatSystem.RollFireCooldown(8, b));
        }
    }
}
