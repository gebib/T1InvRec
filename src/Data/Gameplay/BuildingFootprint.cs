using T1InvRec.Data.World;

namespace T1InvRec.Data.Gameplay;

/// <summary>
///     Structure tiles occupy a rectangle from the origin (north-west cell).
///     The sprite sits on the geometric center of that rectangle — a 2×2 sits on the
///     four-tile intersection. Neighbors may build from the occupied edge, not through it.
/// </summary>
public static class BuildingFootprint {
    public static int WorldX(int tileX, int widthTiles) {
        return WorldCoords.TileToFixed(tileX) + Math.Max(1, widthTiles) * WorldMetrics.HalfTileUnits;
    }

    public static int WorldY(int tileY, int heightTiles) {
        return WorldCoords.TileToFixed(tileY) + Math.Max(1, heightTiles) * WorldMetrics.HalfTileUnits;
    }

    /// <summary>World-space AABB of the occupied tiles (the PathGrid blocker, not a scaled iso diamond).</summary>
    public static (int X, int Y)[] WorldCorners(int tileX, int tileY, int widthTiles, int heightTiles) {
        var x0 = WorldCoords.TileToFixed(tileX);
        var y0 = WorldCoords.TileToFixed(tileY);
        var x1 = WorldCoords.TileToFixed(tileX + Math.Max(1, widthTiles));
        var y1 = WorldCoords.TileToFixed(tileY + Math.Max(1, heightTiles));
        return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)];
    }

    public static bool Contains(int originX, int originY, int widthTiles, int heightTiles, int tileX, int tileY) {
        var w = Math.Max(1, widthTiles);
        var h = Math.Max(1, heightTiles);
        return tileX >= originX && tileX < originX + w && tileY >= originY && tileY < originY + h;
    }

    public static bool AnyTile(int originX, int originY, int widthTiles, int heightTiles, Func<int, int, bool> match) {
        var w = Math.Max(1, widthTiles);
        var h = Math.Max(1, heightTiles);
        for (var dy = 0; dy < h; dy++) {
            for (var dx = 0; dx < w; dx++) {
                if (match(originX + dx, originY + dy)) {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Chebyshev gap between two axis-aligned tile rectangles (0 if they touch or overlap).</summary>
    public static int Chebyshev(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh) {
        var aRight = ax + Math.Max(1, aw) - 1;
        var aBottom = ay + Math.Max(1, ah) - 1;
        var bRight = bx + Math.Max(1, bw) - 1;
        var bBottom = by + Math.Max(1, bh) - 1;
        var dx = ax > bRight ? ax - bRight : bx > aRight ? bx - aRight : 0;
        var dy = ay > bBottom ? ay - bBottom : by > aBottom ? by - aBottom : 0;
        return Math.Max(dx, dy);
    }
}
