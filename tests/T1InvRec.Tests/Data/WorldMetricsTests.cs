using T1InvRec.Data.Definitions;
using T1InvRec.Data.World;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Core;

namespace T1InvRec.Tests.Data;

public sealed class WorldMetricsTests {
    [Fact]
    public void Scale_KeepsExistingFixedPointGrid() {
        Assert.Equal(8, WorldMetrics.MetersPerTile);
        Assert.Equal(128, WorldMetrics.UnitsPerMeter);
        Assert.Equal(1024, WorldMetrics.UnitsPerTile);
        Assert.Equal(1024, FixedVector2.UnitsPerTile);
        Assert.Equal(2, WorldMetrics.NavCellMeters);
        Assert.Equal(4, WorldMetrics.NavCellsPerTile);
        Assert.Equal(128, WorldMetrics.ChunkMeters);
    }

    [Fact]
    public void SquareMap_128TilesIs1024Meters() {
        var layout = MapWorldLayout.From(new MapDef { Width = 128, Height = 128 });
        Assert.Equal(1024, layout.OuterWidthMeters);
        Assert.Equal(1024, layout.OuterHeightMeters);
        Assert.Equal(layout.Outer, layout.Playable);
        Assert.Equal(8, layout.ChunksX);
        Assert.Equal(8, layout.ChunksY);
    }

    [Fact]
    public void RectangularMaps_AreFirstClass() {
        var layout = MapWorldLayout.From(new MapDef { Width = 128, Height = 64, PlayableX = 4, PlayableY = 2, PlayableW = 120, PlayableH = 60 });
        Assert.Equal(1024, layout.OuterWidthMeters);
        Assert.Equal(512, layout.OuterHeightMeters);
        Assert.Equal(32, layout.Playable.MinX);
        Assert.Equal(16, layout.Playable.MinY);
        Assert.Equal(992, layout.Playable.MaxX);
        Assert.Equal(496, layout.Playable.MaxY);
    }

    [Fact]
    public void Conversions_RoundTripTilesAndMeters() {
        Assert.Equal(40, WorldCoords.TileToMeters(5));
        Assert.Equal(5, WorldCoords.MetersToTile(40));
        Assert.Equal(5120, WorldCoords.MetersToFixed(40));
        Assert.Equal(40, WorldCoords.FixedToMeters(5120));
        Assert.Equal(5, WorldCoords.FixedToTile(WorldCoords.TileCenterFixed(5)));
        Assert.Equal(20, WorldCoords.NavCellOfMeters(40));
    }

    [Fact]
    public void NegativeWorld_FloorsToTiles() {
        Assert.Equal(-1, WorldCoords.FixedToTile(-1));
        Assert.Equal(-1, WorldCoords.MetersToTile(-1));
    }
}
