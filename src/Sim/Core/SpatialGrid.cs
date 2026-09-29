using T1InvRec.Data.World;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SpatialGrid.cs
 *
 * Uniform 2D hash for dynamic unit circles. Insert by center; query the AABB of
 * cells that overlap (position ± radius). Linked slots + a touched-cell list so
 * Clear is O(occupied cells), not O(map). No heap alloc on Rebuild / GetNearby
 * after the slot arrays have grown to peak unit count.
 *
 * Sim is fixed-point (no Microsoft.Xna.Framework.Vector2, no Entity wrappers).
 * GetNearby(x, y, radius, results) is the RTS equivalent of
 * GetNearbyEntities(Vector2, float, List<Entity>).
 *
 * Replace:
 *   for i in Alive
 *     for j = i+1 in Alive
 *       if overlap(i, j) resolve
 *
 * With:
 *   grid.Rebuild(Alive)
 *   for each a in Alive
 *     grid.GetNearby(a.X, a.Y, a.radius + maxRadius, nearby)
 *     for each b in nearby where b.Id > a.Id
 *       if overlap(a, b) resolve
 */

/// <summary>Allocation-free uniform grid broad-phase for living units.</summary>
public sealed class SpatialGrid {
    private const int InitialSlots = 64;

    private readonly int _cellSize;
    private readonly int _cellsX;
    private readonly int _cellsY;
    private readonly int _cellCount;
    private readonly int[] _head;
    private readonly int[] _touched;
    private readonly bool[] _listed;
    private int _touchedCount;

    private UnitState[] _items = new UnitState[InitialSlots];
    private int[] _next = new int[InitialSlots];
    private int _used;

    private int[] _slotOf = CreateIdIndex(InitialSlots);
    private int[] _cellOf = CreateIdIndex(InitialSlots);

    private static readonly Comparison<UnitState> ById =
        static (a, b) => a.Id.Value.CompareTo(b.Id.Value);

    public SpatialGrid(int mapTilesX, int mapTilesY, int cellSize = 0) {
        _cellSize = cellSize > 0 ? cellSize : WorldMetrics.UnitsPerTile;
        var tilesX = Math.Max(1, mapTilesX);
        var tilesY = Math.Max(1, mapTilesY);
        var worldW = tilesX * WorldMetrics.UnitsPerTile;
        var worldH = tilesY * WorldMetrics.UnitsPerTile;
        _cellsX = Math.Max(1, (worldW + _cellSize - 1) / _cellSize);
        _cellsY = Math.Max(1, (worldH + _cellSize - 1) / _cellSize);
        _cellCount = _cellsX * _cellsY;
        _head = new int[_cellCount];
        Array.Fill(_head, -1);
        _touched = new int[_cellCount];
        _listed = new bool[_cellCount];
    }

    public int CellSize => _cellSize;
    public int CellsX => _cellsX;
    public int CellsY => _cellsY;
    public int Count => _used;

    public void EnsureCapacity(int units) {
        EnsureSlots(units);
        EnsureId(units);
    }

    /// <summary>
    /// Drop every living unit (skips wrecks). O(units + occupied cells).
    /// Grows slot arrays only when the peak alive count rises.
    /// </summary>
    public void Rebuild(IReadOnlyList<UnitState> units) {
        BeginFill();
        var n = units.Count;
        EnsureSlots(_used + n);
        for (var i = 0; i < n; i++) {
            var unit = units[i];
            if (unit.WreckTicks > 0) {
                continue;
            }

            Insert(unit);
        }
    }

    /// <summary>
    /// Move a unit after <see cref="UnitState.Position"/> changed. No-op when the
    /// center is still in the same cell. Call from TryShift / after a walk step.
    /// </summary>
    public void Relocate(UnitState unit) {
        if (unit.WreckTicks > 0) {
            return;
        }

        var id = unit.Id.Value;
        EnsureId(id);
        var cell = CellIndex(unit.Position.X, unit.Position.Y);
        if (_slotOf[id] >= 0 && _cellOf[id] == cell) {
            return;
        }

        RemoveIfPresent(unit);
        EnsureSlots(_used + 1);
        Insert(unit);
    }

    /// <summary>
    /// Units whose center is within <paramref name="radius"/> (inclusive) of
    /// (<paramref name="x"/>, <paramref name="y"/>). Writes into
    /// <paramref name="results"/> (Clear + Add). Sorted by entity id for lockstep.
    /// Pre-size <paramref name="results"/>; this method does not new a list.
    /// </summary>
    public void GetNearby(int x, int y, int radius, List<UnitState> results, bool sort = true, int maxResults = 0) {
        results.Clear();
        if (_used == 0 || radius < 0) {
            return;
        }

        var r = radius;
        var minCx = CellCoord(x - r, _cellsX);
        var maxCx = CellCoord(x + r, _cellsX);
        var minCy = CellCoord(y - r, _cellsY);
        var maxCy = CellCoord(y + r, _cellsY);
        var radiusSq = (long)r * r;

        for (var cy = minCy; cy <= maxCy; cy++) {
            var row = cy * _cellsX;
            for (var cx = minCx; cx <= maxCx; cx++) {
                for (var slot = _head[row + cx]; slot >= 0; slot = _next[slot]) {
                    var unit = _items[slot];
                    var dx = (long)unit.Position.X - x;
                    var dy = (long)unit.Position.Y - y;
                    if (dx * dx + dy * dy <= radiusSq) {
                        results.Add(unit);
                        if (maxResults > 0 && results.Count >= maxResults) {
                            if (sort && results.Count > 1) {
                                results.Sort(ById);
                            }

                            return;
                        }
                    }
                }
            }
        }

        if (sort && results.Count > 1) {
            results.Sort(ById);
        }
    }

    /// <summary>
    ///     How many centers lie within <paramref name="radius"/>. Stops at
    ///     <paramref name="stopAt"/> so a free cell is an O(1) occupancy probe.
    /// </summary>
    public int CountNearby(int x, int y, int radius, int stopAt = 2) {
        if (_used == 0 || radius < 0 || stopAt <= 0) {
            return 0;
        }

        var r = radius;
        var minCx = CellCoord(x - r, _cellsX);
        var maxCx = CellCoord(x + r, _cellsX);
        var minCy = CellCoord(y - r, _cellsY);
        var maxCy = CellCoord(y + r, _cellsY);
        var radiusSq = (long)r * r;
        var count = 0;
        for (var cy = minCy; cy <= maxCy; cy++) {
            var row = cy * _cellsX;
            for (var cx = minCx; cx <= maxCx; cx++) {
                for (var slot = _head[row + cx]; slot >= 0; slot = _next[slot]) {
                    var unit = _items[slot];
                    var dx = (long)unit.Position.X - x;
                    var dy = (long)unit.Position.Y - y;
                    if (dx * dx + dy * dy <= radiusSq) {
                        count++;
                        if (count >= stopAt) {
                            return count;
                        }
                    }
                }
            }
        }

        return count;
    }

    /// <summary>
    ///     Closest unit inside <paramref name="radius"/> that passes
    ///     <paramref name="match"/>. Tie-break is lower entity id (lockstep).
    /// </summary>
    public UnitState? FindNearest(int x, int y, int radius, Func<UnitState, bool> match) {
        if (_used == 0 || radius < 0 || match is null) {
            return null;
        }

        var r = radius;
        var minCx = CellCoord(x - r, _cellsX);
        var maxCx = CellCoord(x + r, _cellsX);
        var minCy = CellCoord(y - r, _cellsY);
        var maxCy = CellCoord(y + r, _cellsY);
        var radiusSq = (long)r * r;
        UnitState? best = null;
        var bestD = long.MaxValue;
        var bestId = int.MaxValue;
        for (var cy = minCy; cy <= maxCy; cy++) {
            var row = cy * _cellsX;
            for (var cx = minCx; cx <= maxCx; cx++) {
                for (var slot = _head[row + cx]; slot >= 0; slot = _next[slot]) {
                    var unit = _items[slot];
                    if (!match(unit)) {
                        continue;
                    }

                    var dx = (long)unit.Position.X - x;
                    var dy = (long)unit.Position.Y - y;
                    var d = dx * dx + dy * dy;
                    if (d > radiusSq) {
                        continue;
                    }

                    if (d < bestD || (d == bestD && unit.Id.Value < bestId)) {
                        bestD = d;
                        bestId = unit.Id.Value;
                        best = unit;
                    }
                }
            }
        }

        return best;
    }

    /// <summary>
    ///     Unique pairs (idA &lt; idB) whose centers are within
    ///     <paramref name="maxRadius"/>. Walks occupied cells; no per-unit list.
    ///     <paramref name="maxPartners"/> caps how many partners each unit emits
    ///     so a stacked pile cannot go O(N²).
    ///     Idle units only emit idle-idle pairs in the same cell; movers still
    ///     scan the full neighborhood so a moving tank pushes parked ones.
    /// </summary>
    public BroadphaseStats EachPair(int maxRadius, int maxPartners, Func<UnitState, UnitState, bool> onPair) {
        var stats = new BroadphaseStats();
        if (_used == 0 || maxRadius < 0 || onPair is null) {
            return stats;
        }

        if (maxPartners < 1) {
            maxPartners = 1;
        }

        var radiusSq = (long)maxRadius * maxRadius;
        for (var t = 0; t < _touchedCount; t++) {
            var cell = _touched[t];
            for (var slotA = _head[cell]; slotA >= 0; slotA = _next[slotA]) {
                var a = _items[slotA];
                stats.Units++;
                var ax = a.Position.X;
                var ay = a.Position.Y;
                var aActive = a.Moving || a.Order != UnitOrder.Idle;
                int minCx;
                int maxCx;
                int minCy;
                int maxCy;
                if (aActive) {
                    minCx = CellCoord(ax - maxRadius, _cellsX);
                    maxCx = CellCoord(ax + maxRadius, _cellsX);
                    minCy = CellCoord(ay - maxRadius, _cellsY);
                    maxCy = CellCoord(ay + maxRadius, _cellsY);
                } else {
                    var acx = cell % _cellsX;
                    var acy = cell / _cellsX;
                    minCx = Math.Max(0, acx - 1);
                    maxCx = Math.Min(_cellsX - 1, acx + 1);
                    minCy = Math.Max(0, acy - 1);
                    maxCy = Math.Min(_cellsY - 1, acy + 1);
                }

                var partners = 0;
                var neighbors = 0;
                for (var cy = minCy; cy <= maxCy && partners < maxPartners; cy++) {
                    var row = cy * _cellsX;
                    for (var cx = minCx; cx <= maxCx && partners < maxPartners; cx++) {
                        var sameCell = row + cx == cell;
                        for (var slotB = _head[row + cx]; slotB >= 0; slotB = _next[slotB]) {
                            var b = _items[slotB];
                            if (b.Id.Value <= a.Id.Value) {
                                continue;
                            }

                            if (!aActive && !b.Moving && b.Order == UnitOrder.Idle && !sameCell) {
                                continue;
                            }

                            stats.Candidates++;
                            neighbors++;
                            var dx = (long)b.Position.X - ax;
                            var dy = (long)b.Position.Y - ay;
                            if (dx * dx + dy * dy > radiusSq) {
                                continue;
                            }

                            if (!onPair(a, b)) {
                                continue;
                            }

                            stats.Pairs++;
                            partners++;
                            if (partners >= maxPartners) {
                                break;
                            }
                        }
                    }
                }

                if (neighbors > stats.MaxNeighbors) {
                    stats.MaxNeighbors = neighbors;
                }
            }
        }

        return stats;
    }

    private void BeginFill() {
        for (var i = 0; i < _touchedCount; i++) {
            var cell = _touched[i];
            _head[cell] = -1;
            _listed[cell] = false;
        }

        _touchedCount = 0;
        _used = 0;
    }

    private void Insert(UnitState unit) {
        var id = unit.Id.Value;
        EnsureId(id);
        var cell = CellIndex(unit.Position.X, unit.Position.Y);
        if (_head[cell] < 0) {
            Touch(cell);
        }

        var slot = _used++;
        _items[slot] = unit;
        _next[slot] = _head[cell];
        _head[cell] = slot;
        _slotOf[id] = slot;
        _cellOf[id] = cell;
    }

    private void RemoveIfPresent(UnitState unit) {
        var id = unit.Id.Value;
        if ((uint)id >= (uint)_slotOf.Length) {
            return;
        }

        var slot = _slotOf[id];
        if (slot < 0) {
            return;
        }

        var cell = _cellOf[id];
        var prev = -1;
        for (var cur = _head[cell]; cur >= 0; cur = _next[cur]) {
            if (cur == slot) {
                if (prev < 0) {
                    _head[cell] = _next[slot];
                } else {
                    _next[prev] = _next[slot];
                }

                break;
            }

            prev = cur;
        }

        _slotOf[id] = -1;
        _cellOf[id] = -1;
    }

    private void Touch(int cell) {
        if ((uint)cell >= (uint)_cellCount || _listed[cell]) {
            return;
        }

        _listed[cell] = true;
        _touched[_touchedCount++] = cell;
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

    private void EnsureSlots(int needed) {
        if (needed <= _items.Length) {
            return;
        }

        var n = _items.Length;
        while (n < needed) {
            n *= 2;
        }

        Array.Resize(ref _items, n);
        Array.Resize(ref _next, n);
    }

    private void EnsureId(int id) {
        if (id < _slotOf.Length) {
            return;
        }

        var n = _slotOf.Length;
        var next = n;
        while (next <= id) {
            next *= 2;
        }

        Array.Resize(ref _slotOf, next);
        Array.Resize(ref _cellOf, next);
        for (var i = n; i < next; i++) {
            _slotOf[i] = -1;
            _cellOf[i] = -1;
        }
    }

    private static int[] CreateIdIndex(int length) {
        var a = new int[length];
        Array.Fill(a, -1);
        return a;
    }
}

/// <summary>One <see cref="SpatialGrid.EachPair"/> walk. No heap.</summary>
public struct BroadphaseStats {
    public int Units;
    public int Candidates;
    public int Pairs;
    public int MaxNeighbors;
}
