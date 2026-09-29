using T1InvRec.Data.World;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Snapshots;

/*
 * Uniform world-space hash of snapshot units. Box-select queries an AABB of
 * cells instead of testing every unit against the marquee.
 */

/// <summary>Allocation-free spatial index over one snapshot's unit list.</summary>
public sealed class SnapshotSpatial {
    private int _cellSize = WorldMetrics.UnitsPerTile;
    private int _cellsX = 1;
    private int _cellsY = 1;
    private int[] _head = [-1];
    private int[] _next = [];
    private int[] _index = [];
    private int _used;

    public int Count => _used;

    public void Rebuild(IReadOnlyList<SnapshotUnit> units, int mapTilesX, int mapTilesY) {
        _cellSize = WorldMetrics.UnitsPerTile;
        var tilesX = Math.Max(1, mapTilesX);
        var tilesY = Math.Max(1, mapTilesY);
        _cellsX = tilesX;
        _cellsY = tilesY;
        var cells = _cellsX * _cellsY;
        if (_head.Length != cells) {
            _head = new int[cells];
        }

        Array.Fill(_head, -1);
        var n = units.Count;
        if (_next.Length < n) {
            _next = new int[n];
            _index = new int[n];
        }

        _used = 0;
        for (var i = 0; i < n; i++) {
            var u = units[i];
            var cell = CellIndex(u.X, u.Y);
            _index[_used] = i;
            _next[_used] = _head[cell];
            _head[cell] = _used;
            _used++;
        }
    }

    public void QueryAabb(int minX, int minY, int maxX, int maxY, List<int> results) {
        results.Clear();
        if (_used == 0 || maxX < minX || maxY < minY) {
            return;
        }

        var minCx = CellCoord(minX, _cellsX);
        var maxCx = CellCoord(maxX, _cellsX);
        var minCy = CellCoord(minY, _cellsY);
        var maxCy = CellCoord(maxY, _cellsY);
        for (var cy = minCy; cy <= maxCy; cy++) {
            var row = cy * _cellsX;
            for (var cx = minCx; cx <= maxCx; cx++) {
                for (var slot = _head[row + cx]; slot >= 0; slot = _next[slot]) {
                    results.Add(_index[slot]);
                }
            }
        }
    }

    private int CellIndex(int x, int y) {
        return CellCoord(y, _cellsY) * _cellsX + CellCoord(x, _cellsX);
    }

    private int CellCoord(int world, int cells) {
        var c = WorldCoords.FloorDiv(world, _cellSize);
        if (c < 0) {
            return 0;
        }

        return c >= cells ? cells - 1 : c;
    }
}
