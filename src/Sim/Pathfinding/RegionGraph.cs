namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/RegionGraph.cs
 *
 * Hierarchical A*: PathGrid sectors + 4-way portal graph. Portals are cached
 * on build (one tile per shared edge) so steering never rescans the map.
 */

/// <summary>Coarse walkability graph over <see cref="PathGrid"/> sectors.</summary>
public sealed class RegionGraph {
    public const int SectorTiles = 8;

    private static readonly (int Dx, int Dy)[] Dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private int[][] _neighbors = [];
    private bool[] _open = [];
    private int[] _portalX = [];
    private int[] _portalY = [];
    private int[] _came = [];
    private int[] _cost = [];
    private bool[] _seen = [];
    private readonly PriorityQueue<int, int> _openQ = new();
    private int _mapW;
    private int _mapH;

    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Count => Width * Height;

    public void Build(PathGrid grid) {
        _mapW = grid.Width;
        _mapH = grid.Height;
        Width = Math.Max(1, (grid.Width + SectorTiles - 1) / SectorTiles);
        Height = Math.Max(1, (grid.Height + SectorTiles - 1) / SectorTiles);
        var n = Width * Height;
        _open = new bool[n];
        _neighbors = new int[n][];
        _portalX = new int[n * 4];
        _portalY = new int[n * 4];
        Array.Fill(_portalX, int.MinValue);
        for (var id = 0; id < n; id++) {
            Bounds(id, out var x0, out var y0, out var x1, out var y1);
            var open = false;
            for (var y = y0; y < y1 && !open; y++) {
                for (var x = x0; x < x1; x++) {
                    if (grid.IsWalkable(x, y)) {
                        open = true;
                        break;
                    }
                }
            }

            _open[id] = open;
        }

        for (var id = 0; id < n; id++) {
            if (!_open[id]) {
                _neighbors[id] = [];
                continue;
            }

            var rx = id % Width;
            var ry = id / Width;
            var links = new List<int>(4);
            for (var d = 0; d < 4; d++) {
                var nx = rx + Dirs[d].Dx;
                var ny = ry + Dirs[d].Dy;
                if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) {
                    continue;
                }

                var other = ny * Width + nx;
                if (!_open[other] || !TryLink(grid, id, other, out var px, out var py)) {
                    continue;
                }

                _portalX[id * 4 + d] = px;
                _portalY[id * 4 + d] = py;
                links.Add(other);
            }

            _neighbors[id] = links.ToArray();
        }
    }

    public bool IsOpen(int id) {
        return (uint)id < (uint)Count && _open[id];
    }

    public int IdOf(int tileX, int tileY) {
        var rx = Math.Clamp(tileX / SectorTiles, 0, Math.Max(0, Width - 1));
        var ry = Math.Clamp(tileY / SectorTiles, 0, Math.Max(0, Height - 1));
        return ry * Width + rx;
    }

    public void Bounds(int id, out int x0, out int y0, out int x1, out int y1) {
        var rx = id % Math.Max(1, Width);
        var ry = id / Math.Max(1, Width);
        x0 = rx * SectorTiles;
        y0 = ry * SectorTiles;
        x1 = Math.Min(_mapW <= 0 ? x0 + SectorTiles : _mapW, x0 + SectorTiles);
        y1 = Math.Min(_mapH <= 0 ? y0 + SectorTiles : _mapH, y0 + SectorTiles);
    }

    public IReadOnlyList<int> Neighbors(int id) {
        return (uint)id < (uint)_neighbors.Length ? _neighbors[id] : [];
    }

    public bool TryPortal(int fromId, int toId, out int px, out int py) {
        px = 0;
        py = 0;
        if (!IsOpen(fromId) || !IsOpen(toId)) {
            return false;
        }

        var rx = fromId % Width;
        var ry = fromId / Width;
        var tx = toId % Width;
        var ty = toId / Width;
        var dx = tx - rx;
        var dy = ty - ry;
        var d = -1;
        if (dx == 1 && dy == 0) {
            d = 0;
        } else if (dx == -1 && dy == 0) {
            d = 1;
        } else if (dx == 0 && dy == 1) {
            d = 2;
        } else if (dx == 0 && dy == -1) {
            d = 3;
        }

        if (d < 0) {
            return false;
        }

        var i = fromId * 4 + d;
        if ((uint)i >= (uint)_portalX.Length || _portalX[i] == int.MinValue) {
            return false;
        }

        px = _portalX[i];
        py = _portalY[i];
        return true;
    }

    public List<int> FindPath(int sx, int sy, int gx, int gy) {
        var path = new List<int>();
        FindPath(sx, sy, gx, gy, path);
        return path;
    }

    public void FindPath(int sx, int sy, int gx, int gy, List<int> path) {
        path.Clear();
        if (Count == 0) {
            return;
        }

        var start = NearestOpen(IdOf(sx, sy));
        var goal = NearestOpen(IdOf(gx, gy));
        if (start < 0 || goal < 0) {
            return;
        }

        if (start == goal) {
            path.Add(start);
            return;
        }

        var n = Count;
        EnsureSearch(n);
        Array.Fill(_came, -1, 0, n);
        Array.Fill(_cost, int.MaxValue, 0, n);
        Array.Clear(_seen, 0, n);
        _openQ.Clear();
        _cost[start] = 0;
        _openQ.Enqueue(start, Heuristic(start, goal) * 1_000_000 + start);
        _seen[start] = true;
        while (_openQ.Count > 0) {
            var current = _openQ.Dequeue();
            if (current == goal) {
                Reconstruct(_came, current, path);
                return;
            }

            foreach (var next in Neighbors(current)) {
                var tentative = _cost[current] + 10;
                if (tentative >= _cost[next]) {
                    continue;
                }

                _came[next] = current;
                _cost[next] = tentative;
                var f = (tentative + Heuristic(next, goal)) * 1_000_000 + next;
                if (!_seen[next]) {
                    _seen[next] = true;
                }

                _openQ.Enqueue(next, f);
            }
        }
    }

    private void EnsureSearch(int n) {
        if (_came.Length >= n) {
            return;
        }

        _came = new int[n];
        _cost = new int[n];
        _seen = new bool[n];
    }

    public static int NextOnPath(IReadOnlyList<int> path, int current, int goalId) {
        if (path.Count == 0) {
            return goalId;
        }

        for (var i = 0; i < path.Count; i++) {
            if (path[i] != current) {
                continue;
            }

            return i + 1 < path.Count ? path[i + 1] : path[^1];
        }

        return path[^1];
    }

    private bool TryLink(PathGrid grid, int fromId, int toId, out int px, out int py) {
        Bounds(fromId, out var ax0, out var ay0, out var ax1, out var ay1);
        Bounds(toId, out var bx0, out var by0, out var bx1, out var by1);
        px = 0;
        py = 0;
        var found = false;
        var best = int.MaxValue;
        if (ax1 == bx0 || bx1 == ax0) {
            var xFrom = ax1 == bx0 ? ax1 - 1 : ax0;
            var xTo = ax1 == bx0 ? bx0 : bx1 - 1;
            var y0 = Math.Max(ay0, by0);
            var y1 = Math.Min(ay1, by1);
            var mid = (y0 + y1) / 2;
            for (var y = y0; y < y1; y++) {
                if (!grid.IsWalkable(xFrom, y) || !grid.IsWalkable(xTo, y)) {
                    continue;
                }

                var d = Math.Abs(y - mid);
                if (d < best) {
                    best = d;
                    px = xFrom;
                    py = y;
                    found = true;
                }
            }

            return found;
        }

        if (ay1 == by0 || by1 == ay0) {
            var yFrom = ay1 == by0 ? ay1 - 1 : ay0;
            var yTo = ay1 == by0 ? by0 : by1 - 1;
            var x0 = Math.Max(ax0, bx0);
            var x1 = Math.Min(ax1, bx1);
            var mid = (x0 + x1) / 2;
            for (var x = x0; x < x1; x++) {
                if (!grid.IsWalkable(x, yFrom) || !grid.IsWalkable(x, yTo)) {
                    continue;
                }

                var d = Math.Abs(x - mid);
                if (d < best) {
                    best = d;
                    px = x;
                    py = yFrom;
                    found = true;
                }
            }
        }

        return found;
    }

    private int NearestOpen(int id) {
        if (IsOpen(id)) {
            return id;
        }

        for (var r = 1; r < Math.Max(Width, Height); r++) {
            var rx = id % Width;
            var ry = id / Width;
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) {
                        continue;
                    }

                    var nx = rx + dx;
                    var ny = ry + dy;
                    if ((uint)nx >= (uint)Width || (uint)ny >= (uint)Height) {
                        continue;
                    }

                    var other = ny * Width + nx;
                    if (IsOpen(other)) {
                        return other;
                    }
                }
            }
        }

        return -1;
    }

    private int Heuristic(int a, int b) {
        var ax = a % Width;
        var ay = a / Width;
        var bx = b % Width;
        var by = b / Width;
        return Math.Abs(ax - bx) + Math.Abs(ay - by);
    }

    private static void Reconstruct(int[] came, int current, List<int> path) {
        path.Clear();
        while (current != -1) {
            path.Add(current);
            current = came[current];
        }

        path.Reverse();
    }
}
