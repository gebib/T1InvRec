using T1InvRec.Data.Enums;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Tech;

namespace T1InvRec.Tests.Sim;

public sealed class TechTreeSystemTests {
    [Fact]
    public void NaafSpine_GatesAirAndNavalBehindRadar() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var data = pack.Registry;
        var tech = new TechTreeSystem();
        var hq = new HashSet<string> { "naaf_hq" };
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, [], "naaf_hq"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_power_plant"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_refinery"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_training_facility"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_armor_forge"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_airfield"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, hq, "naaf_naval_yard"));

        var factory = new HashSet<string> { "naaf_hq", "naaf_training_facility", "naaf_armor_forge" };
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, factory, "naaf_sentinel_tank"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, factory, "naaf_radar"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, factory, "naaf_airfield"));

        var radar = new HashSet<string>(factory) { "naaf_radar" };
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, radar, "naaf_airfield"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, radar, "naaf_naval_yard"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, radar, "naaf_railgun_tank"));

        var t2 = new HashSet<string>(radar) { "naaf_tech_lab" };
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, t2, "naaf_railgun_tank"));
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, t2, "naaf_particle_accelerator"));
        Assert.False(tech.IsUnlocked(data, FactionId.NAAF, t2, "naaf_antimatter"));

        var sw = new HashSet<string>(t2) { "naaf_particle_accelerator" };
        Assert.True(tech.IsUnlocked(data, FactionId.NAAF, sw, "naaf_antimatter"));
    }

    [Fact]
    public void OfficialNames_MatchPrototypeSpine() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        Assert.Equal("building.naaf.hq.name", pack.Registry.Building("naaf_hq").DisplayNameKey);
        Assert.Equal("building.acf.ccc.name", pack.Registry.Building("acf_ccc").DisplayNameKey);
        Assert.Equal("building.ufo.geo_core.name", pack.Registry.Building("ufo_geo_core").DisplayNameKey);
        Assert.Equal("unit.naaf.railgun_tank.name", pack.Registry.Unit("naaf_railgun_tank").DisplayNameKey);
        Assert.Equal("unit.acf.type99_dominator.name", pack.Registry.Unit("acf_type99_dominator").DisplayNameKey);
        Assert.Equal("unit.ufo.acquisition_skimmer.name", pack.Registry.Unit("ufo_acquisition_skimmer").DisplayNameKey);
    }
}
