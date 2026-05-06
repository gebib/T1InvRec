using T1InvRec.Data.Definitions;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/PathGrid.cs
 *
 * Walkability grid from MapDef. Water, trees, and tiles outside the playable
 * world bounds are blocked. Cells currently match visual tiles (8 m); nav will
 * subdivide to WorldMetrics.NavCellMeters without moving unit positions.
 */

/// <summary>Navigation grid derived from map tiles and buildings.</summary>
public sealed class PathGrid {
    private readonly bool[] _blocked;

    public PathGrid(MapDef map) {
        Width = map.Width;
        Height = map.Height;
        _blocked = new bool[Width * Height];
        for (var y = 0; y < Height; y++) {
            for (var x = 0; x < Width; x++) {
                var t = map.TileAt(x, y);
                _blocked[y * Width + x] = !map.InPlayable(x, y) || t is 'W' or 'T';
            }
        }
    }

    public int Width { get; }
    public int Height { get; }

    public bool IsWalkable(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return false;
        }

        return !_blocked[y * Width + x];
    }

    public void SetBlocked(int x, int y, int footprint, bool blocked) {
        SetBlocked(x, y, footprint, footprint, blocked);
    }

    public void SetBlocked(int x, int y, int width, int height, bool blocked) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        for (var dy = 0; dy < h; dy++) {
            for (var dx = 0; dx < w; dx++) {
                var tx = x + dx;
                var ty = y + dy;
                if ((uint)tx < (uint)Width && (uint)ty < (uint)Height) {
                    _blocked[ty * Width + tx] = blocked;
                }
            }
        }
    }
}
