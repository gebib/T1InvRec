using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Pathfinding;

/// <summary>Why a footprint cell cannot take a structure.</summary>
public enum PlacementBlock {
    None,
    Terrain,
    Structure,
    Unit,
    Resource,
    Radius
}

/// <summary>One cell of a placement preview.</summary>
public readonly struct PlacementTile {
    public PlacementTile(int tileX, int tileY, PlacementBlock block) {
        TileX = tileX;
        TileY = tileY;
        Block = block;
    }

    public int TileX { get; }
    public int TileY { get; }
    public PlacementBlock Block { get; }
    public bool Ok => Block == PlacementBlock.None;
}

/// <summary>
///     Place on walkable ground, not through objects, and only within
///     <see cref="BuildRadiusTiles"/> of a completed owned structure (any side, including outposts).
/// </summary>
public static class PlacementRules {
    /// <summary>Max Chebyshev gap from the new footprint to the nearest owned complete building.</summary>
    public const int BuildRadiusTiles = 3;

    public static PlacementBlock BlockAt(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int tileX,
        int tileY,
        int ignoreUnitId = 0) {
        if (!grid.IsWalkable(tileX, tileY)) {
            return PlacementBlock.Terrain;
        }

        if (buildings.Occupies(tileX, tileY)) {
            return PlacementBlock.Structure;
        }

        foreach (var unit in units.Alive) {
            if (unit.Id.Value == ignoreUnitId) {
                continue;
            }

            if (unit.Position.TileX == tileX && unit.Position.TileY == tileY) {
                return PlacementBlock.Unit;
            }
        }

        foreach (var node in economy.Ore) {
            if (node.Remaining > 0 && node.TileX == tileX && node.TileY == tileY) {
                return PlacementBlock.Resource;
            }
        }

        return PlacementBlock.None;
    }

    public static bool InBuildRadius(BuildingStore buildings, int playerId, int tileX, int tileY, int footprint) {
        var size = Math.Max(1, footprint);
        foreach (var building in buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
                continue;
            }

            var bSize = Math.Max(1, building.Footprint);
            if (Chebyshev(tileX, tileY, size, building.TileX, building.TileY, bSize) <= BuildRadiusTiles) {
                return true;
            }
        }

        return false;
    }

    public static PlacementTile[] Query(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int originX,
        int originY,
        int footprint) {
        var size = Math.Max(1, footprint);
        var tiles = new PlacementTile[size * size];
        var inRadius = InBuildRadius(buildings, playerId, originX, originY, size);
        var i = 0;
        for (var dy = 0; dy < size; dy++) {
            for (var dx = 0; dx < size; dx++) {
                var x = originX + dx;
                var y = originY + dy;
                var block = BlockAt(grid, buildings, units, economy, x, y);
                if (block == PlacementBlock.None && !inRadius) {
                    block = PlacementBlock.Radius;
                }

                tiles[i++] = new PlacementTile(x, y, block);
            }
        }

        return tiles;
    }

    public static bool CanPlace(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int originX,
        int originY,
        int footprint,
        bool requireRadius,
        int ignoreUnitId = 0) {
        var size = Math.Max(1, footprint);
        if (requireRadius && !InBuildRadius(buildings, playerId, originX, originY, size)) {
            return false;
        }

        for (var dy = 0; dy < size; dy++) {
            for (var dx = 0; dx < size; dx++) {
                if (BlockAt(grid, buildings, units, economy, originX + dx, originY + dy, ignoreUnitId) != PlacementBlock.None) {
                    return false;
                }
            }
        }

        return true;
    }

    public static (int X, int Y)? FindSpot(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int nearX,
        int nearY,
        int footprint) {
        for (var r = 0; r < BuildRadiusTiles + 4; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) {
                        continue;
                    }

                    var x = nearX + dx;
                    var y = nearY + dy;
                    if (CanPlace(grid, buildings, units, economy, playerId, x, y, footprint, requireRadius: true)) {
                        return (x, y);
                    }
                }
            }
        }

        return null;
    }

    private static int Chebyshev(int ax, int ay, int aSize, int bx, int by, int bSize) {
        var aRight = ax + aSize - 1;
        var aBottom = ay + aSize - 1;
        var bRight = bx + bSize - 1;
        var bBottom = by + bSize - 1;
        var dx = ax > bRight ? ax - bRight : bx > aRight ? bx - aRight : 0;
        var dy = ay > bBottom ? ay - bBottom : by > aBottom ? by - aBottom : 0;
        return Math.Max(dx, dy);
    }
}
