using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Sim;

public sealed class SuperweaponGameplayTests {
    [Fact]
    public void Superweapon_DrawsMorePowerThanAPlant() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        Assert.True(pack.Registry.Building("naaf_tempest").PowerRequired > pack.Registry.Building("naaf_power_plant").PowerProvided / 2);
        Assert.True(pack.Registry.Building("naaf_antimatter").PowerRequired >= 150);
        Assert.True(pack.Registry.Building("acf_tsar").PowerRequired >= 120);
        Assert.True(pack.Registry.Building("ufo_event_horizon").PowerRequired >= 150);
        Assert.True(pack.Registry.Building("naaf_radar").PowerRequired > 0);
    }

    [Fact]
    public void LowPower_PausesCharge() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var data = pack.Registry;
        var sw = sim.Buildings.Create(0, "naaf_tempest", 6, 4, 1800, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_tech_lab", 8, 4, 1000, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_armor_forge", 10, 4, 1400, 0, 2, 2);
        sw.Cooldown = 40;
        sim.Power.Refresh(data, sim.Buildings);
        Assert.True(sim.Power.LowPower(0));
        SuperweaponSystem.TickCharge(data, sim.Buildings, sim.Power);
        Assert.Equal(40, sw.Cooldown);

        sim.Buildings.Create(0, "naaf_power_plant", 12, 4, 800, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_power_plant", 14, 4, 800, 0, 2, 2);
        sim.Power.Refresh(data, sim.Buildings);
        Assert.False(sim.Power.LowPower(0));
        SuperweaponSystem.TickCharge(data, sim.Buildings, sim.Power);
        Assert.Equal(39, sw.Cooldown);
    }

    [Fact]
    public void Tempest_LaunchesBoltAndStartsRecharge() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_tempest", 4, 4, 1800, 0, 2, 2);
        sw.Cooldown = 0;
        sim.Enqueue(new GameCommand {
            Type = CommandType.FireSuperweapon,
            PlayerId = 0,
            Source = sw.Id,
            Destination = FixedVector2.FromTile(18, 4)
        });
        sim.Step();
        Assert.True(sw.Cooldown > 0);
        Assert.True(sim.Superweapons.Bolts.Count > 0 || sim.LastWorldEvents.Any(e => e.Kind.Contains("tempest", StringComparison.Ordinal) || e.Kind == "explode"));
    }

    [Fact]
    public void Overload_DamagesNeighborsNotSelfAndDoesNotWildFire() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_tempest", 5, 5, 1800, 0, 2, 2);
        var hut = sim.Buildings.Create(1, "acf_ccc", 7, 5, 800, 0, 2, 2);
        var ranger = sim.Units.Create(1, "acf_red_guard", FixedVector2.FromTile(8, 6), 120);
        sw.Cooldown = 0;
        sw.OverloadTicks = SuperweaponSystem.OverloadStartTicks;
        var hp = sw.Hp;
        SuperweaponSystem.TickWorld(
            pack.Registry, sim.Buildings, sim.Units, sim.Bridges, sim.PathGrid, sim.Superweapons, new DeterministicRng(3),
            sim.Map.Width, sim.Map.Height, sim.LastWorldEvents, null);
        Assert.Equal(0, sw.Cooldown);
        Assert.Equal(hp, sw.Hp);
        Assert.Empty(sim.Superweapons.Bolts);
        Assert.True(hut.Hp < 800 || ranger.Hp < 120);
    }

    [Fact]
    public void ReadyNonTempest_StaysReadyWithoutOverload() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_antimatter", 5, 5, 1800, 0, 2, 2);
        PowerUp(sim, pack);
        sw.Cooldown = 0;
        sw.Hp = 1800;
        for (var i = 0; i < SuperweaponSystem.OverloadStartTicks + 160; i++) {
            SuperweaponSystem.TickCharge(pack.Registry, sim.Buildings, sim.Power, sim.LastWorldEvents);
        }

        SuperweaponSystem.TickWorld(
            pack.Registry, sim.Buildings, sim.Units, sim.Bridges, sim.PathGrid, sim.Superweapons, new DeterministicRng(3),
            sim.Map.Width, sim.Map.Height, sim.LastWorldEvents, null);
        Assert.Equal(0, sw.Cooldown);
        Assert.Equal(0, sw.OverloadTicks);
        Assert.Equal(1800, sw.Hp);
        Assert.Empty(sim.Superweapons.Bolts);
    }

    [Fact]
    public void Tempest_EmitsAlarmWhenCritical() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_tempest", 5, 5, 1800, 0, 2, 2);
        PowerUp(sim, pack);
        sw.Cooldown = 0;
        sw.OverloadTicks = SuperweaponSystem.OverloadStartTicks - 1;
        SuperweaponSystem.TickCharge(pack.Registry, sim.Buildings, sim.Power, sim.LastWorldEvents);
        Assert.Equal(SuperweaponSystem.OverloadStartTicks, sw.OverloadTicks);
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "sw_tempest_alarm");
    }

    [Fact]
    public void DisableCooldowns_SnapsSuperweaponReady() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_tempest", 5, 5, 1800, 0, 2, 2);
        PowerUp(sim, pack);
        sw.Cooldown = 400;
        SuperweaponSystem.TickCharge(pack.Registry, sim.Buildings, sim.Power, disableCooldowns: true);
        Assert.Equal(0, sw.Cooldown);
    }

    [Fact]
    public void Snapshot_HasRadarOnlyWithRadarBuilding() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var snap = sim.Snapshot();
        Assert.False(snap.HasRadar[0]);
        sim.Buildings.Create(0, "naaf_radar", 8, 8, 600, 0, 2, 2);
        snap = sim.Snapshot();
        Assert.True(snap.HasRadar[0]);
    }

    [Fact]
    public void OneOfEachSuperweapon_UntilDestroyed() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack, credits: 20000);
        sim.Buildings.Create(0, "naaf_tech_lab", 10, 10, 1000, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_particle_accelerator", 12, 10, 900, 0, 2, 2);

        Produce(sim, "naaf_tempest");
        var afterFirst = sim.Economy.Credits(0);
        Assert.Equal(1, sim.Production.CountOf(0, "naaf_tempest"));
        Produce(sim, "naaf_tempest");
        Assert.Equal(1, sim.Production.CountOf(0, "naaf_tempest"));
        Assert.Equal(afterFirst, sim.Economy.Credits(0));

        Produce(sim, "naaf_antimatter");
        Assert.Equal(1, sim.Production.CountOf(0, "naaf_antimatter"));

        Hold(sim, "naaf_tempest");
        Hold(sim, "naaf_tempest");
        Assert.Equal(0, sim.Production.CountOf(0, "naaf_tempest"));

        var constructing = sim.Buildings.Create(0, "naaf_tempest", 14, 10, 1800, 80, 2, 2);
        Produce(sim, "naaf_tempest");
        Assert.Equal(0, sim.Production.CountOf(0, "naaf_tempest"));
        sim.Buildings.Kill(constructing);

        var standing = sim.Buildings.Create(0, "naaf_tempest", 16, 10, 1800, 0, 2, 2);
        Produce(sim, "naaf_tempest");
        Assert.Equal(0, sim.Production.CountOf(0, "naaf_tempest"));

        sim.Buildings.Kill(standing);
        Produce(sim, "naaf_tempest");
        Assert.Equal(1, sim.Production.CountOf(0, "naaf_tempest"));
    }

    [Fact]
    public void SuperweaponConstructionComplete_NotifiesEveryBase() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var sim = Match(pack);
        var sw = sim.Buildings.Create(0, "naaf_tempest", 8, 8, 1800, 1, 2, 2);
        sim.Step();
        Assert.True(sw.IsComplete);
        Assert.Contains(sim.LastWorldEvents, e => e.Kind == "sw_detected_tempest");
    }

    private static void Produce(Simulation sim, string defId) {
        sim.Enqueue(new GameCommand { Type = CommandType.Produce, PlayerId = 0, DefId = defId });
        sim.Step();
    }

    private static void Hold(Simulation sim, string defId) {
        sim.Enqueue(new GameCommand { Type = CommandType.HoldCancel, PlayerId = 0, DefId = defId });
        sim.Step();
    }

    private static void PowerUp(Simulation sim, DataPack pack) {
        sim.Buildings.Create(0, "naaf_power_plant", 20, 4, 800, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_power_plant", 22, 4, 800, 0, 2, 2);
        sim.Buildings.Create(0, "naaf_power_plant", 24, 4, 800, 0, 2, 2);
        sim.Power.Refresh(pack.Registry, sim.Buildings);
        Assert.False(sim.Power.LowPower(0));
    }

    private static Simulation Match(DataPack pack, int credits = 8000) {
        var map = pack.Registry.Map("hilo_bay");
        return new Simulation(pack.Registry, map, new SimulationSettings {
            Seed = 3,
            EnableAi = false,
            HumanPlayerCount = 1,
            StartingCredits = credits,
            Players = [
                new SimPlayerSlot { PlayerId = 0, Faction = FactionId.NAAF, IsHuman = true, SpawnSlot = 0 },
                new SimPlayerSlot { PlayerId = 1, Faction = FactionId.ACF, IsHuman = false, SpawnSlot = 1 }
            ]
        });
    }
}
