using T1InvRec.Data.World;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/FormationMotion.cs
 *
 * Open ground: each unit steers at its own stand tile from the first tick.
 * Shared flow is only for terrain that blocks that line. Once peeling, never
 * fall back to the click field or the group orbits the click forever.
 */

/// <summary>When to leave the shared field and when a mover has arrived.</summary>
public static class FormationMotion {
    public static int ArriveUnits => WorldMetrics.UnitsPerTile * 2;

    public static bool FarFromGoal(UnitState unit) => !ShouldPeel(unit);

    public static bool ShouldPeel(UnitState unit) {
        if (unit.Peeling) {
            return true;
        }

        var near = (long)ArriveUnits * ArriveUnits;
        if ((unit.Position - unit.Goal).LengthSquared <= near) {
            return true;
        }

        return (unit.Position - unit.NavAnchor).LengthSquared <= near;
    }

    public static int StopRadius(int collisionRadius) {
        return Math.Max(Math.Max(1, collisionRadius), WorldMetrics.UnitsPerTile / 4);
    }

    public static bool Arrived(UnitState unit, int collisionRadius) {
        var r = StopRadius(collisionRadius);
        return (unit.Position - unit.Goal).LengthSquared <= (long)r * r;
    }

    public static FixedVector2 Sample(UnitState unit) => unit.Position;

    /// <summary>
    ///     One tile toward the stand slot is free (no corner-cut). Open ground
    ///     uses this the whole march; a wall falls through to the shared field.
    /// </summary>
    public static bool NextStepOpen(PathGrid grid, UnitState unit) {
        var x = unit.Position.TileX;
        var y = unit.Position.TileY;
        var gx = unit.Goal.TileX;
        var gy = unit.Goal.TileY;
        if (x == gx && y == gy) {
            return true;
        }

        var nx = x + Math.Sign(gx - x);
        var ny = y + Math.Sign(gy - y);
        if (nx != x && ny != y && (!grid.IsWalkable(nx, y) || !grid.IsWalkable(x, ny))) {
            return false;
        }

        return grid.IsWalkable(nx, ny);
    }

    public static FixedVector2 Follow(UnitState unit, FixedVector2 flowWaypoint) {
        if (ShouldPeel(unit)) {
            unit.Peeling = true;
            return unit.Goal;
        }

        return flowWaypoint;
    }
}
