using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/PathfindingSystem.cs
 *
 * 8-direction A* on PathGrid. Returns world-space waypoints (tile centers).
 */

/// <summary>Deterministic A* pathfinding.</summary>
public sealed class PathfindingSystem {
    private static readonly (int x, int y)[] Dirs = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1)
    ];

    public List<FixedVector2> FindPath(PathGrid grid, int sx, int sy, int gx, int gy, Func<int, int, bool>? blocked = null, bool naval = false) {
        if (!Passable(grid, sx, sy, gx, gy, blocked, startOrGoal: true, naval)) {
            (sx, sy) = NearestWalkable(grid, sx, sy, blocked, naval);
        }

        if (!Passable(grid, gx, gy, gx, gy, blocked, startOrGoal: true, naval)) {
            (gx, gy) = NearestWalkable(grid, gx, gy, blocked, naval);
        }

        if (!Passable(grid, sx, sy, gx, gy, blocked, startOrGoal: true, naval)
            || !Passable(grid, gx, gy, gx, gy, blocked, startOrGoal: true, naval)) {
            return [];
        }

        var w = grid.Width;
        var h = grid.Height;
        var start = sy * w + sx;
        var goal = gy * w + gx;
        var came = new int[w * h];
        Array.Fill(came, -1);
        var gScore = new int[w * h];
        Array.Fill(gScore, int.MaxValue);
        gScore[start] = 0;

        var open = new PriorityQueue<int, int>();
        open.Enqueue(start, Heuristic(sx, sy, gx, gy) * 1_000_000 + start);
        var inOpen = new bool[w * h];
        inOpen[start] = true;

        while (open.Count > 0) {
            var current = open.Dequeue();
            if (current == goal) {
                return Reconstruct(came, current, w);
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
                var tentative = gScore[current] + step;
                if (tentative >= gScore[ni]) {
                    continue;
                }

                came[ni] = current;
                gScore[ni] = tentative;
                var f = (tentative + Heuristic(nx, ny, gx, gy)) * 1_000_000 + ni;
                open.Enqueue(ni, f);
            }
        }

        return [];
    }

    private static int Heuristic(int x, int y, int gx, int gy) {
        var dx = Math.Abs(x - gx);
        var dy = Math.Abs(y - gy);
        return 10 * (dx + dy) + 4 * Math.Min(dx, dy);
    }

    private static List<FixedVector2> Reconstruct(int[] came, int current, int w) {
        var tiles = new List<(int x, int y)>();
        while (current != -1) {
            tiles.Add((current % w, current / w));
            current = came[current];
        }

        tiles.Reverse();
        var path = new List<FixedVector2>(tiles.Count);
        foreach (var (x, y) in tiles) {
            path.Add(FixedVector2.FromTile(x, y));
        }

        return path;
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
