using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Pathfinding;

/// <summary>
///     Unique stand tiles around a command point so a group does not contest one cell.
///     Group assigns from each unit's current offset so left stays left.
/// </summary>
public static class GoalSlots {
    public static FixedVector2 NextFree(PathGrid grid, HashSet<long> reserved, int originX, int originY) {
        return Near(grid, reserved, originX, originY, originX, originY);
    }

    /// <summary>
    ///     Closest unique walkable tile to <paramref name="preferredX"/>,
    ///     <paramref name="preferredY"/>; falls back to the click cluster.
    /// </summary>
    public static FixedVector2 Near(
        PathGrid grid,
        HashSet<long> reserved,
        int preferredX,
        int preferredY,
        int clusterX,
        int clusterY) {
        if (TryRing(grid, reserved, preferredX, preferredY, out var hit)) {
            return hit;
        }

        if (TryRing(grid, reserved, clusterX, clusterY, out hit)) {
            return hit;
        }

        reserved.Add(Pack(clusterX, clusterY));
        return FixedVector2.FromTile(clusterX, clusterY);
    }

    private static bool TryRing(PathGrid grid, HashSet<long> reserved, int ox, int oy, out FixedVector2 slot) {
        for (var r = 0; r < 32; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r && r > 0) {
                        continue;
                    }

                    var x = ox + dx;
                    var y = oy + dy;
                    if (!grid.IsWalkable(x, y)) {
                        continue;
                    }

                    var key = Pack(x, y);
                    if (reserved.Contains(key)) {
                        continue;
                    }

                    reserved.Add(key);
                    slot = FixedVector2.FromTile(x, y);
                    return true;
                }
            }
        }

        slot = default;
        return false;
    }

    public static long Pack(int x, int y) => ((long)x << 32) ^ (uint)y;
}
