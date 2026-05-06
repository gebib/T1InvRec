namespace T1InvRec.Data.World;

/*
 * File: src/Data/World/WorldCoords.cs
 *
 * Integer conversions between visual tiles, meters, navigation cells, and fixed-point world units.
 * Rendering may convert the results to float for sprites; Sim must keep these integers.
 */

/// <summary>Centralized world / tile / nav / fixed-point conversions. No MonoGame types.</summary>
public static class WorldCoords {
    public static int TileToMeters(int tile) {
        return tile * WorldMetrics.MetersPerTile;
    }

    public static int MetersToTile(int meters) {
        return FloorDiv(meters, WorldMetrics.MetersPerTile);
    }

    public static int MetersToFixed(int meters) {
        return meters * WorldMetrics.UnitsPerMeter;
    }

    public static int FixedToMeters(int units) {
        return FloorDiv(units, WorldMetrics.UnitsPerMeter);
    }

    public static int TileToFixed(int tile) {
        return tile * WorldMetrics.UnitsPerTile;
    }

    public static int TileCenterFixed(int tile) {
        return TileToFixed(tile) + WorldMetrics.HalfTileUnits;
    }

    public static int FixedToTile(int units) {
        return FloorDiv(units, WorldMetrics.UnitsPerTile);
    }

    public static int NavCellOfFixed(int units) {
        return FloorDiv(units, WorldMetrics.NavCellMeters * WorldMetrics.UnitsPerMeter);
    }

    public static int NavCellOfMeters(int meters) {
        return FloorDiv(meters, WorldMetrics.NavCellMeters);
    }

    public static int NavCellToFixed(int cell) {
        return cell * WorldMetrics.NavCellMeters * WorldMetrics.UnitsPerMeter;
    }

    /// <summary>Toward-negative-infinity division so negative world coords map to tiles correctly.</summary>
    public static int FloorDiv(int value, int divisor) {
        if (divisor <= 0) {
            return 0;
        }

        if (value >= 0) {
            return value / divisor;
        }

        return (value - divisor + 1) / divisor;
    }
}
