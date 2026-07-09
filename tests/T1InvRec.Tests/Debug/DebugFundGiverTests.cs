using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class DebugFundGiverTests {
    [Fact]
    public void Give_LocalPlayer_FillsEveryStockAndDoesNotPayAi() {
        var sim = Match();
        var beforeAiCredits = sim.Economy.Credits(1);
        var beforeAiOre = sim.Economy.OreStock(1);
        var line = DebugFundGiver.Give(sim, 0, toAi: false);
        Assert.Contains("local player", line, StringComparison.Ordinal);
        AssertFilled(sim, 0);
        Assert.Equal(beforeAiCredits, sim.Economy.Credits(1));
        Assert.Equal(beforeAiOre, sim.Economy.OreStock(1));
    }

    [Fact]
    public void Give_ToAi_FillsEveryAiIncludingUfoAndNotTheLocalHuman() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 1000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 },
                new SimPlayerSlot { PlayerId = 2, Faction = FactionId.UFO_Kethrani, IsHuman = false, SpawnSlot = 2 }
            ]
        });
        var line = DebugFundGiver.Give(sim, 0, toAi: true);
        Assert.Contains("2 AI", line, StringComparison.Ordinal);
        Assert.Equal(1000, sim.Economy.Credits(0));
        Assert.Equal(pack.Registry.Balance.StartingOre, sim.Economy.OreStock(0));
        AssertFilled(sim, 1);
        AssertFilled(sim, 2);
        Assert.True(sim.Economy.TrySpend(2, new ResourceCost { Credits = 400, Specimens = 10, Water = 5, Geo = 5 }, FactionId.UFO_Kethrani));
    }

    [Fact]
    public void Give_ToAi_NoAi_LeavesStocks() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        var sim = new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 2,
            StartingCredits = 1000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = true, SpawnSlot = 1 }
            ]
        });
        var line = DebugFundGiver.Give(sim, 0, toAi: true);
        Assert.Contains("no AI", line, StringComparison.Ordinal);
        Assert.Equal(1000, sim.Economy.Credits(0));
        Assert.Equal(1000, sim.Economy.Credits(1));
        Assert.Equal(pack.Registry.Balance.StartingOre, sim.Economy.OreStock(0));
    }

    private static void AssertFilled(Simulation sim, int playerId) {
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.Credits(playerId));
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.OreStock(playerId));
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.Oil(playerId));
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.Water(playerId));
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.Specimens(playerId));
        Assert.Equal(DebugFundGiver.Unlimited, sim.Economy.Geo(playerId));
    }

    private static Simulation Match() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 1000,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
    }
}
