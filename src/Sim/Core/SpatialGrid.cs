namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/SpatialGrid.cs
 *
 * Broad-phase stub kept for the 50k-scale architecture. Skeletal combat still scans Alive lists.
 * CellSize is 4 visual tiles (32 m) — query radius, not a unit snap grid.
 */

/// <summary>Placeholder spatial index (not required at current unit counts).</summary>
public sealed class SpatialGrid {
    public int CellSize { get; init; } = FixedVector2.UnitsPerTile * 4;
}
