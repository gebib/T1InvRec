using T1InvRec.Data.Loading;
using T1InvRec.Data.Validation;

namespace T1InvRec.Tests.Data;

public sealed class DataValidationTests {
    [Fact]
    public void SpinePack_LoadsAndValidates() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        Assert.Equal(3, pack.Registry.Factions.Count);
        Assert.True(pack.Registry.Buildings.ContainsKey("naaf_particle_accelerator"));
        Assert.True(pack.Registry.Units.ContainsKey("naaf_railgun_tank"));
        Assert.True(pack.Registry.Units.ContainsKey("acf_type99_dominator"));
        Assert.True(pack.Registry.Units.ContainsKey("ufo_acquisition_skimmer"));
        Assert.True(pack.Registry.Units.ContainsKey("ufo_keth_voran"));
        Assert.True(pack.Registry.Buildings.ContainsKey("common_wall"));
        Assert.Equal(6, pack.Registry.Missions.Count);
        Assert.True(pack.Registry.Maps.ContainsKey("hilo_bay"));
        Assert.Equal(128, pack.Registry.Maps["naaf_m01_first_contact"].Width);
        Assert.Equal(192, pack.Registry.Maps["naaf_m02_silence_breaks"].Width);
        Assert.Equal("UFO_Kethrani", pack.Registry.Factions["UFO_Kethrani"].Folder);
        Assert.False(string.IsNullOrWhiteSpace(pack.DataHash));
        Assert.False(string.IsNullOrWhiteSpace(pack.SimulationHash));
    }

    [Fact]
    public void Validator_RejectsMissingProductionBuilding() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        pack.Registry.Units["naaf_ranger_squad"].ProducedFromBuildingId = "missing_prereq_building";
        var result = new DefinitionValidator().Validate(pack.Registry);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("missing_prereq_building", StringComparison.Ordinal));
    }

    [Fact]
    public void Validator_RejectsMissingWeapon() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        pack.Registry.Units["naaf_ranger_squad"].WeaponId = "weapon_does_not_exist";
        var result = new DefinitionValidator().Validate(pack.Registry);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("weapon_does_not_exist", StringComparison.Ordinal));
    }

    [Fact]
    public void Validator_RejectsBadFactionFolder() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        pack.Registry.Factions["NAAF"].Folder = "NATO";
        var result = new DefinitionValidator().Validate(pack.Registry);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("NATO", StringComparison.Ordinal));
    }
}
