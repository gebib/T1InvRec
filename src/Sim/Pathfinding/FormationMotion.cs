using T1InvRec.Data.World;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/FormationMotion.cs
 *
 * Shared flow toward the click, then a sticky peel onto a personal stand tile.
 * Peeling must not fall back to the field or the group orbits the click forever.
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

    public static FixedVector2 Follow(UnitState unit, FixedVector2 flowWaypoint) {
        if (ShouldPeel(unit)) {
            unit.Peeling = true;
            return unit.Goal;
        }

        return flowWaypoint;
    }
}
