using T1InvRec.Data.World;

namespace T1InvRec.Data.Gameplay;

/*
 * File: src/Data/Gameplay/CollisionBody.cs
 *
 * Two collision layers — the usual RTS / flow-field split:
 *
 *   1. Static nav (A*, flow field, building placement)
 *      Buildings and terrain block whole visual tiles via PathGrid.
 *      Units do not stamp nav cells; they steer around each other in world space.
 *
 *   2. Dynamic agents (local avoidance, later physics)
 *      Each unit is a circle in Cartesian meters. Infantry is a fraction of an
 *      8 m tile so squads can stand close; vehicles are larger. The debug overlay
 *      draws these circles, not occupancy tiles.
 *
 * Do not shrink building footprints to sprite pixels independently of PathGrid —
 * the overlay, placement, and flow field must use the same tile rectangle.
 */

/// <summary>Authoritative unit collision radii in fixed-point world units.</summary>
public static class CollisionBody {
    /// <summary>Infantry / hero. Diameter ≈ 0.41 tiles — matches existing separation of 420.</summary>
    public const int InfantryRadius = 210;

    /// <summary>Tanks and hover craft. Still smaller than one 8 m tile.</summary>
    public const int VehicleRadius = 320;

    public const int HarvesterRadius = 340;
    public const int McvRadius = 400;
    public const int NavalRadius = 360;
    public const int AircraftRadius = 280;

    /// <summary>
    ///     Dense debug piles can put thousands of units in one cell. Resolving every
    ///     pair is O(N²). Each unit still unsticks from this many partners per pass;
    ///     leftover overlap is handled on the next pass/tick.
    /// </summary>
    public const int MaxPartnersPerPass = 16;

    public static int UnitRadius(string? category) {
        return category?.Trim().ToLowerInvariant() switch {
            "infantry" or "hero" or "engineer" => InfantryRadius,
            "vehicle" => VehicleRadius,
            "harvester" or "logistics" => HarvesterRadius,
            "mcv" => McvRadius,
            "naval" => NavalRadius,
            "aircraft" => AircraftRadius,
            _ => InfantryRadius
        };
    }

    public static int Separation(int radiusA, int radiusB) {
        return Math.Max(1, radiusA) + Math.Max(1, radiusB);
    }

    /// <summary>How much of one visual tile this radius covers (debug / tests).</summary>
    public static float RadiusTiles(int radiusUnits) {
        return radiusUnits / (float)WorldMetrics.UnitsPerTile;
    }
}
