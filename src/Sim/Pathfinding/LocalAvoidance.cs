using T1InvRec.Data.World;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/LocalAvoidance.cs
 *
 * Standard RTS crowding: terrain is PathGrid; friendlies are not nav walls.
 * Idle allies step off a mover's heading (make-way) faster than a walk.
 * Ordered units keep their paths. Radial unstick is enough for two movers —
 * extra tangent slip on every overlap is what turns a march into a left-right wiggle.
 */

internal static class LocalAvoidance {
    internal static readonly Func<int, int, bool> NeverBlocked = static (_, _) => false;

    internal static readonly (int Dx, int Dy)[] Neighbors = [
        (1, 0), (-1, 0), (0, 1), (0, -1),
        (1, 1), (1, -1), (-1, 1), (-1, -1),
    ];

    internal static int PassagePriority(UnitOrder order) {
        return order == UnitOrder.Idle ? 0 : 1;
    }

    internal static bool ShouldYield(int blockerPriority, int moverPriority, bool friendly) {
        return friendly && blockerPriority < moverPriority;
    }

    /// <summary>Give-way is urgent: step off the lane faster than a normal walk.</summary>
    internal static int YieldSpeed(int moveSpeed) {
        var walk = Math.Max(1, moveSpeed);
        return walk * 2;
    }

    internal static bool ActivelyMoving(bool moving, UnitOrder order) {
        return moving && order != UnitOrder.Idle;
    }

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

    internal static (int X, int Y) PerpSlip(int dx, int dy, int dist, int amount, int sign) {
        if (dist <= 0 || amount <= 0) {
            return (0, 0);
        }

        return (-dy * sign * amount / dist, dx * sign * amount / dist);
    }

    internal static int YieldSign(int cross, int deadband, int fallbackSign) {
        if (cross > deadband) {
            return 1;
        }

        if (cross < -deadband) {
            return -1;
        }

        return fallbackSign == 0 ? 1 : fallbackSign;
    }

    internal static (int X, int Y) YieldOffset(
        int headingX,
        int headingY,
        int headingLen,
        int fromX,
        int fromY,
        int fromDist,
        int amount,
        int sign,
        bool inLane) {
        var rx = 0;
        var ry = 0;
        if (fromDist > 0) {
            var away = Math.Max(32, amount / 2);
            rx = fromX * away / fromDist;
            ry = fromY * away / fromDist;
            if (headingLen > 0) {
                var along = (rx * (long)headingX + ry * (long)headingY) / headingLen;
                if (along > 0) {
                    rx -= (int)(headingX * along / headingLen);
                    ry -= (int)(headingY * along / headingLen);
                }
            }
        }

        if (!inLane) {
            return (rx, ry);
        }

        var (px, py) = PerpSlip(headingX, headingY, headingLen, amount, sign);
        return (px + rx, py + ry);
    }

    internal static int LookAhead(int minDist) {
        return minDist + WorldMetrics.UnitsPerTile;
    }

    internal static (int X, int Y) UnstickOffset(int idA, int idB, int radius) {
        var len = Math.Max(64, radius);
        return ((idA * 3 + idB * 7) & 7) switch {
            0 => (len, 0),
            1 => (len, len),
            2 => (0, len),
            3 => (-len, len),
            4 => (-len, 0),
            5 => (-len, -len),
            6 => (0, -len),
            _ => (len, -len)
        };
    }

    private static long Dist2(int ax, int ay, int bx, int by) {
        var dx = (long)ax - bx;
        var dy = (long)ay - by;
        return dx * dx + dy * dy;
    }
}
