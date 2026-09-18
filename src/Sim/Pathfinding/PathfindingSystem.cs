using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/PathfindingSystem.cs
 *
 * 8-direction A* on PathGrid. Returns world-space waypoints (tile centers).
 * Search buffers are reused so a stuck-unit repath does not allocate the map.
 */

/// <summary>Deterministic A* pathfinding.</summary>
public sealed class PathfindingSystem {
    private static readonly (int x, int y)[] Dirs = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1)
    ];

    private int[] _came = [];
    private int[] _gScore = [];
    private readonly PriorityQueue<int, int> _open = new();

    public List<FixedVector2> FindPath(PathGrid grid, int sx, int sy, int gx, int gy, Func<int, int, bool>? blocked = null, bool naval = false) {
        var path = new List<FixedVector2>();
        FindPath(grid, sx, sy, gx, gy, path, blocked, naval);
        return path;
    }

    public void FindPath(
        PathGrid grid,
        int sx,
        int sy,
        int gx,
        int gy,
        List<FixedVector2> path,
        Func<int, int, bool>? blocked = null,
        bool naval = false) {
        path.Clear();
        if (!Passable(grid, sx, sy, gx, gy, blocked, startOrGoal: true, naval)) {
            (sx, sy) = NearestWalkable(grid, sx, sy, blocked, naval);
        }

        if (!Passable(grid, gx, gy, gx, gy, blocked, startOrGoal: true, naval)) {
            (gx, gy) = NearestWalkable(grid, gx, gy, blocked, naval);
        }

        if (!Passable(grid, sx, sy, gx, gy, blocked, startOrGoal: true, naval)
            || !Passable(grid, gx, gy, gx, gy, blocked, startOrGoal: true, naval)) {
            return;
        }

        var w = grid.Width;
        var h = grid.Height;
        var cells = w * h;
        Ensure(cells);
        Array.Fill(_came, -1, 0, cells);
        Array.Fill(_gScore, int.MaxValue, 0, cells);
        _open.Clear();

        var start = sy * w + sx;
        var goal = gy * w + gx;
        _gScore[start] = 0;
        _open.Enqueue(start, Heuristic(sx, sy, gx, gy) * 1_000_000 + start);

        while (_open.Count > 0) {
            var current = _open.Dequeue();
            if (current == goal) {
                Reconstruct(_came, current, w, path);
                return;
            }

            var cx = current % w;
            var cy = current / w;
            foreach (var (dx, dy) in Dirs) {
                var nx = cx + dx;
                var ny = cy + dy;
                if (!Passable(grid, nx, ny, gx, gy, blocked, startOrGoal: false, naval)) {
                    continue;
                }

                if (dx != 0 && dy != 0
                    && (!Passable(grid, cx + dx, cy, gx, gy, blocked, startOrGoal: false, naval)
                        || !Passable(grid, cx, cy + dy, gx, gy, blocked, startOrGoal: false, naval))) {
                    continue;
                }

                var ni = ny * w + nx;
                var step = dx == 0 || dy == 0 ? 10 : 14;
                var tentative = _gScore[current] + step;
                if (tentative >= _gScore[ni]) {
                    continue;
                }

                _came[ni] = current;
                _gScore[ni] = tentative;
                var f = (tentative + Heuristic(nx, ny, gx, gy)) * 1_000_000 + ni;
                _open.Enqueue(ni, f);
            }
        }
    }

    private void Ensure(int cells) {
        if (_came.Length >= cells) {
            return;
        }

        _came = new int[cells];
        _gScore = new int[cells];
    }

    private static int Heuristic(int x, int y, int gx, int gy) {
        var dx = Math.Abs(x - gx);
        var dy = Math.Abs(y - gy);
        return 10 * (dx + dy) + 4 * Math.Min(dx, dy);
    }

    private static void Reconstruct(int[] came, int current, int w, List<FixedVector2> path) {
        path.Clear();
        while (current != -1) {
            path.Add(FixedVector2.FromTile(current % w, current / w));
            current = came[current];
        }

        path.Reverse();
    }

    private static bool Passable(PathGrid grid, int x, int y, int gx, int gy, Func<int, int, bool>? blocked, bool startOrGoal, bool naval) {
        if (!grid.Passable(x, y, naval)) {
            return false;
        }

        if (startOrGoal || (x == gx && y == gy) || blocked is null) {
            return true;
        }

        return !blocked(x, y);
    }

    private static (int x, int y) NearestWalkable(PathGrid grid, int x, int y, Func<int, int, bool>? blocked = null, bool naval = false) {
        for (var r = 0; r < 8; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Passable(grid, x + dx, y + dy, x + dx, y + dy, blocked, startOrGoal: true, naval)) {
                        return (x + dx, y + dy);
                    }
                }
            }
        }

        return (x, y);
    }
}
