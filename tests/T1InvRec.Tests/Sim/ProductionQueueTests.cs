using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Production;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class ProductionQueueTests {
    private static Simulation Fresh() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var map = pack.Registry.Map("hilo_bay");
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = 20000,
            Players = [new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 }]
        });
    }

    [Fact]
    public void Produce_QueuesManyAndRunsOneAtATime() {
        var sim = Fresh();
        var plant = sim.Production;
        Produce(sim, "naaf_power_plant");
        Produce(sim, "naaf_power_plant");
        Produce(sim, "naaf_training_facility");
        Assert.Equal(3, plant.Jobs(0).Count);
        Assert.Equal("naaf_power_plant", plant.Front(0)!.DefId);
        Assert.True(plant.Jobs(0)[1].Remaining == plant.Jobs(0)[1].Total);
        Assert.True(plant.Jobs(0)[2].Remaining == plant.Jobs(0)[2].Total);
        WaitUntil(sim, () => sim.ReadyToPlace[0] is not null);
        Assert.Equal("naaf_power_plant", sim.ReadyToPlace[0]);
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "construction_complete");
        Assert.Equal(3, plant.Jobs(0).Count);
        Assert.True(plant.Jobs(0)[1].Remaining == plant.Jobs(0)[1].Total);
    }

    [Fact]
    public void Produce_EmitsTrainingAck_ForBuildingsAndUnits() {
        var sim = Fresh();
        Produce(sim, "naaf_power_plant");
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "training");
    }

    [Fact]
    public void ReadyBuilding_BlocksNextUntilPlaced() {
        var sim = Fresh();
        Produce(sim, "naaf_power_plant");
        Produce(sim, "naaf_training_facility");
        WaitUntil(sim, () => sim.ReadyToPlace[0] == "naaf_power_plant");
        for (var i = 0; i < 40; i++) {
            sim.Step();
        }

        Assert.Equal("naaf_power_plant", sim.ReadyToPlace[0]);
        Assert.Equal(2, sim.Production.Jobs(0).Count);
        Assert.Equal("naaf_training_facility", sim.Production.Jobs(0)[1].DefId);
        Assert.Equal(sim.Production.Jobs(0)[1].Total, sim.Production.Jobs(0)[1].Remaining);

        var spot = PlacementRulesFind(sim);
        sim.Enqueue(new GameCommand {
            Type = CommandType.PlaceBuilding,
            PlayerId = 0,
            DefId = "naaf_power_plant",
            Destination = FixedVector2.FromTile(spot.X, spot.Y)
        });
        sim.Step();
        Assert.Null(sim.ReadyToPlace[0]);
        Assert.Equal("naaf_training_facility", sim.Production.Front(0)!.DefId);
        Assert.False(sim.Production.Front(0)!.Ready);
    }

    [Fact]
    public void HoldCancel_HaltsThenRefunds_AndCancelsQueuedExtrasImmediately() {
        var sim = Fresh();
        var start = sim.Economy.Credits(0);
        Produce(sim, "naaf_power_plant");
        Produce(sim, "naaf_power_plant");
        Produce(sim, "naaf_power_plant");
        Assert.Equal(3, sim.Production.CountOf(0, "naaf_power_plant"));
        var afterBuy = sim.Economy.Credits(0);
        Assert.True(afterBuy < start);

        Hold(sim, "naaf_power_plant");
        Assert.Equal(2, sim.Production.CountOf(0, "naaf_power_plant"));
        Assert.False(sim.Production.Front(0)!.Standby);
        Assert.True(sim.Economy.Credits(0) > afterBuy);

        var afterExtra = sim.Economy.Credits(0);
        Hold(sim, "naaf_power_plant");
        Assert.Equal(1, sim.Production.CountOf(0, "naaf_power_plant"));
        Assert.False(sim.Production.Front(0)!.Standby);
        Assert.True(sim.Economy.Credits(0) > afterExtra);

        Hold(sim, "naaf_power_plant");
        Assert.True(sim.Production.Front(0)!.Standby);

        var beforeCancel = sim.Economy.Credits(0);
        Hold(sim, "naaf_power_plant");
        Assert.Equal(0, sim.Production.CountOf(0, "naaf_power_plant"));
        Assert.True(sim.Economy.Credits(0) > beforeCancel);
    }

    [Fact]
    public void Units_DoNotWaitForPlacement_AndFollowChronologicalQueue() {
        var sim = Fresh();
        Produce(sim, "naaf_training_facility");
        WaitUntil(sim, () => sim.ReadyToPlace[0] == "naaf_training_facility");
        var spot = PlacementRulesFind(sim);
        sim.Enqueue(new GameCommand {
            Type = CommandType.PlaceBuilding,
            PlayerId = 0,
            DefId = "naaf_training_facility",
            Destination = FixedVector2.FromTile(spot.X, spot.Y)
        });
        sim.Step();
        var beforeUnits = sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad");
        Produce(sim, "naaf_ranger_squad");
        Produce(sim, "naaf_ranger_squad");
        WaitUntil(sim, () => sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad") >= beforeUnits + 1);
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "unit_ready");
        WaitUntil(sim, () => sim.Units.Alive.Count(u => u.PlayerId == 0 && u.DefId == "naaf_ranger_squad") >= beforeUnits + 2);
        Assert.Equal(0, sim.Production.CountOf(0, "naaf_ranger_squad"));
    }

    [Fact]
    public void LowPower_PowerPlantStillBuysAndBuildsSlowly() {
        var sim = Fresh();
        DrainPower(sim);
        Assert.True(sim.Power.LowPower(0));
        var credits = sim.Economy.Credits(0);
        Produce(sim, "naaf_power_plant");
        Assert.True(sim.Economy.Credits(0) < credits);
        var job = sim.Production.Front(0);
        Assert.NotNull(job);
        Assert.Equal("naaf_power_plant", job!.DefId);
        var start = job.Remaining;
        for (var i = 0; i < 8; i++) {
            sim.Step();
        }

        Assert.True(job.Remaining < start);
        Assert.True(job.Remaining >= start - 5);
    }

    [Fact]
    public void Advance_LowPower_HoldsUnitsUntilPowerReturns() {
        var book = new ProductionBook();
        book.Enqueue(0, "naaf_ranger_squad", false, 20);
        static bool Power(string id) => id == "naaf_power_plant";
        book.Advance(0, stall: true, Power);
        Assert.Equal(20, book.Front(0)!.Remaining);
        book.Advance(0, stall: false, Power);
        Assert.Equal(19, book.Front(0)!.Remaining);
    }

    [Fact]
    public void Advance_LowPower_PowerPlantCutsAheadAndKeepsMoving() {
        var book = new ProductionBook();
        book.Enqueue(0, "naaf_ranger_squad", false, 20);
        book.Enqueue(0, "naaf_power_plant", true, 20);
        static bool Power(string id) => id == "naaf_power_plant";
        book.Advance(0, stall: true, Power);
        Assert.Equal("naaf_power_plant", book.Front(0)!.DefId);
        Assert.Equal(19, book.Front(0)!.Remaining);
        Assert.Equal("naaf_ranger_squad", book.Jobs(0)[1].DefId);
        Assert.Equal(20, book.Jobs(0)[1].Remaining);
    }

    [Fact]
    public void ConstructionTick_LowPower_PowerBuildingKeepsGoingOthersHold() {
        var sys = new ProductionSystem();
        var buildings = new BuildingStore();
        var plant = buildings.Create(0, "naaf_power_plant", 0, 0, 800, 10, 2, 2);
        var barracks = buildings.Create(0, "naaf_training_facility", 4, 0, 900, 10, 2, 2);
        static bool Power(string id) => id == "naaf_power_plant";
        sys.Tick(buildings, _ => true, Power, tick: 0);
        Assert.Equal(9, plant.BuildRemaining);
        Assert.Equal(10, barracks.BuildRemaining);
        sys.Tick(buildings, _ => true, Power, tick: 1);
        Assert.Equal(9, plant.BuildRemaining);
        Assert.Equal(10, barracks.BuildRemaining);
        sys.Tick(buildings, _ => false, Power, tick: 2);
        Assert.Equal(8, plant.BuildRemaining);
        Assert.Equal(9, barracks.BuildRemaining);
    }

    private static void DrainPower(Simulation sim) {
        sim.Buildings.Create(0, "naaf_antimatter", 28, 28, 2500, 0, 2, 2);
        sim.Step();
    }

    private static void Produce(Simulation sim, string defId) {
        sim.Enqueue(new GameCommand { Type = CommandType.Produce, PlayerId = 0, DefId = defId });
        sim.Step();
    }

    private static void Hold(Simulation sim, string defId) {
        sim.Enqueue(new GameCommand { Type = CommandType.HoldCancel, PlayerId = 0, DefId = defId });
        sim.Step();
    }

    private static void WaitUntil(Simulation sim, Func<bool> done) {
        for (var i = 0; i < 8000; i++) {
            if (done()) {
                return;
            }

            sim.Step();
        }

        Assert.Fail("timed out waiting for production");
    }

    private static (int X, int Y) PlacementRulesFind(Simulation sim) {
        var hq = sim.Buildings.FindHq(0);
        Assert.NotNull(hq);
        var spot = T1InvRec.Sim.Pathfinding.PlacementRules.FindSpot(
            sim.PathGrid, sim.Buildings, sim.Units, sim.Economy, 0, hq!.TileX, hq.TileY, 2, 2);
        Assert.True(spot.HasValue);
        return spot!.Value;
    }
}
