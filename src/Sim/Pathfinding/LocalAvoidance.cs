using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/LocalAvoidance.cs
 *
 * Neighbor detours and idle give-way when A* hits another unit.
 */

internal static class LocalAvoidance {
    internal static readonly (int Dx, int Dy)[] Neighbors = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1),
    ];

    internal static FixedVector2 Detour(
        PathGrid grid,
        FixedVector2 position,
        FixedVector2 waypoint,
        FixedVector2 goal,
        int speed,
        Func<int, int, bool> blocked) {
        var ux = position.TileX;
        var uy = position.TileY;
        var gx = goal.TileX;
        var gy = goal.TileY;
        var wx = waypoint.TileX;
        var wy = waypoint.TileY;
        var nowToWp = Dist2(ux, uy, wx, wy);
        var bestScore = long.MaxValue;
        var best = position;
        foreach (var (dx, dy) in Neighbors) {
            var nx = ux + dx;
            var ny = uy + dy;
            if (!grid.IsWalkable(nx, ny) || blocked(nx, ny)) {
                continue;
            }

            var toGoal = Dist2(nx, ny, gx, gy);
            var toWp = Dist2(nx, ny, wx, wy);
            var score = toGoal * 16 + toWp;
            if (toWp > nowToWp) {
                score += 50;
            }

            if (score < bestScore) {
                bestScore = score;
                best = FixedVector2.FromTile(nx, ny);
            }
        }

        return bestScore == long.MaxValue ? position : position.MoveTowards(best, speed);
    }

    internal static (int Dx, int Dy)[] GiveWayOrder(int fromX, int fromY, int moverX, int moverY) {
        var ordered = Neighbors.ToArray();
        Array.Sort(ordered, (a, b) => {
            var da = Dist2(fromX + a.Dx, fromY + a.Dy, moverX, moverY);
            var db = Dist2(fromX + b.Dx, fromY + b.Dy, moverX, moverY);
            return db.CompareTo(da);
        });
        return ordered;
    }

    private static long Dist2(int ax, int ay, int bx, int by) {
        var dx = (long)ax - bx;
        var dy = (long)ay - by;
        return dx * dx + dy * dy;
    }
}
