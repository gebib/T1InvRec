using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Sim;

public sealed class PowerSystemTests {
    [Fact]
    public void HqProvidesPower_AndLowPowerTracksDraw() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 8000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
        sim.Power.Refresh(pack.Registry, sim.Buildings);
        Assert.True(sim.Power.Provided(0) >= 100);
        Assert.False(sim.Power.LowPower(0));
    }
}
