using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;

namespace T1InvRec.Tests.Data;

public sealed class CollisionBodyTests {
    [Fact]
    public void InfantryRadius_IsFractionOfTile_AndKeepsLegacySeparation() {
        Assert.Equal(210, CollisionBody.UnitRadius("infantry"));
        Assert.Equal(210, CollisionBody.UnitRadius("hero"));
        Assert.Equal(420, CollisionBody.Separation(CollisionBody.InfantryRadius, CollisionBody.InfantryRadius));
        Assert.True(CollisionBody.RadiusTiles(CollisionBody.InfantryRadius) < 0.25f);
        Assert.True(CollisionBody.RadiusTiles(CollisionBody.McvRadius) < 0.5f);
    }

    [Fact]
    public void Vehicles_AreLargerThanInfantry_StillUnderOneTile() {
        Assert.True(CollisionBody.UnitRadius("vehicle") > CollisionBody.UnitRadius("infantry"));
        Assert.True(CollisionBody.UnitRadius("mcv") > CollisionBody.UnitRadius("vehicle"));
        Assert.True(CollisionBody.UnitRadius("vehicle") < WorldMetrics.UnitsPerTile);
    }

    [Fact]
    public void BuildingFootprint_WorldCorners_MatchOccupiedTiles() {
        var corners = BuildingFootprint.WorldCorners(3, 5, 2, 2);
        Assert.Equal(WorldCoords.TileToFixed(3), corners[0].X);
        Assert.Equal(WorldCoords.TileToFixed(5), corners[0].Y);
        Assert.Equal(WorldCoords.TileToFixed(5), corners[2].X);
        Assert.Equal(WorldCoords.TileToFixed(7), corners[2].Y);
        Assert.Equal(2 * WorldMetrics.UnitsPerTile, corners[2].X - corners[0].X);
    }

    [Fact]
    public void SpineBuildings_UseTwoTileLots_MatchingPlaceholderSprites() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var hq = pack.Registry.Building("naaf_hq");
        Assert.Equal(2, hq.WidthTiles);
        Assert.Equal(2, hq.HeightTiles);
        Assert.Equal(1, pack.Registry.Building("common_wall").WidthTiles);
    }
}
