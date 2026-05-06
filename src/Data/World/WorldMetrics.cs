namespace T1InvRec.Data.World;

/*
 * File: src/Data/World/WorldMetrics.cs
 *
 * Authoritative world scale for simulation, editor, and rendering.
 * Visual tiles stay 128×64 dimetric diamonds; this only names what a tile means in meters.
 *
 * Keep integer fixed-point in Sim (UnitsPerMeter). Do not use IEEE floats for
 * authoritative positions, speeds, or ranges — lockstep clients must match.
 */

/// <summary>World scale: 1 sim meter, mapped onto the existing 1024-units-per-tile grid.</summary>
public static class WorldMetrics {
    /// <summary>One visual / authored map tile is this many meters on a side.</summary>
    public const int MetersPerTile = 8;

    /// <summary>
    /// Fixed-point subunits per meter. Chosen so <see cref="UnitsPerTile"/> stays 1024
    /// and existing speeds, ranges, and positions do not change.
    /// </summary>
    public const int UnitsPerMeter = 128;

    /// <summary>Fixed-point subunits per visual tile. Must stay 1024 for current gameplay numbers.</summary>
    public const int UnitsPerTile = MetersPerTile * UnitsPerMeter;

    /// <summary>Navigation cell size in meters. PathGrid still uses one cell per visual tile until chunked nav lands.</summary>
    public const int NavCellMeters = 2;

    public const int NavCellsPerTile = MetersPerTile / NavCellMeters;

    /// <summary>Terrain / nav chunk in navigation cells (64×64 cells = 128 m).</summary>
    public const int ChunkNavCells = 64;

    public const int ChunkMeters = ChunkNavCells * NavCellMeters;

    public const int HalfTileUnits = UnitsPerTile / 2;
}
