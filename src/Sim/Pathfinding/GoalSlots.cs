using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Pathfinding;

/// <summary>
///     Unique stand tiles around a command point so a group does not contest one cell.
/// </summary>
public static class GoalSlots {
    public static FixedVector2 NextFree(PathGrid grid, HashSet<long> reserved, int originX, int originY) {
        for (var r = 0; r < 32; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r && r > 0) {
                        continue;
                    }

                    var x = originX + dx;
                    var y = originY + dy;
                    if (!grid.IsWalkable(x, y)) {
                        continue;
                    }

                    var key = Pack(x, y);
                    if (reserved.Contains(key)) {
                        continue;
                    }

                    reserved.Add(key);
                    return FixedVector2.FromTile(x, y);
                }
            }
        }

        reserved.Add(Pack(originX, originY));
        return FixedVector2.FromTile(originX, originY);
    }

    public static long Pack(int x, int y) => ((long)x << 32) ^ (uint)y;
}
