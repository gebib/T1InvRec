using T1InvRec.Data.Definitions;

namespace T1InvRec.Data.World;

/*
 * File: src/Data/World/MapWorldLayout.cs
 *
 * Derives outer (red) and playable (blue) world bounds from MapDef tile data.
 * Authoring stays in tiles; gameplay and the editor consume meters.
 */

/// <summary>World-meter layout for one map: outer authored area vs playable area.</summary>
public sealed class MapWorldLayout {
    public MapWorldLayout(WorldBounds outer, WorldBounds playable, int tileWidth, int tileHeight) {
        Outer = outer;
        Playable = playable;
        TileWidth = tileWidth;
        TileHeight = tileHeight;
    }

    public WorldBounds Outer { get; }
    public WorldBounds Playable { get; }
    public int TileWidth { get; }
    public int TileHeight { get; }
    public int OuterWidthMeters => Outer.Width;
    public int OuterHeightMeters => Outer.Height;
    public int PlayableWidthMeters => Playable.Width;
    public int PlayableHeightMeters => Playable.Height;
    public int ChunksX => ChunkCount(Outer.Width);
    public int ChunksY => ChunkCount(Outer.Height);

    public static MapWorldLayout From(MapDef map) {
        var tw = Math.Max(0, map.Width);
        var th = Math.Max(0, map.Height);
        var outer = WorldBounds.FromTiles(0, 0, tw, th);
        var px = map.HasPlayableRect ? map.PlayableX : 0;
        var py = map.HasPlayableRect ? map.PlayableY : 0;
        var pw = map.HasPlayableRect ? map.PlayableW : tw;
        var ph = map.HasPlayableRect ? map.PlayableH : th;
        var playable = WorldBounds.FromTiles(px, py, pw, ph);
        return new MapWorldLayout(outer, playable, tw, th);
    }

    private static int ChunkCount(int meters) {
        if (meters <= 0) {
            return 0;
        }

        return (meters + WorldMetrics.ChunkMeters - 1) / WorldMetrics.ChunkMeters;
    }
}
