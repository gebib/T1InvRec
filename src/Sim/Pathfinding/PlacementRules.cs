using T1InvRec.Data.Gameplay;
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
        return InBuildRadius(buildings, playerId, tileX, tileY, footprint, footprint);
    }

    public static bool InBuildRadius(BuildingStore buildings, int playerId, int tileX, int tileY, int width, int height) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        foreach (var building in buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
                continue;
            }

            if (BuildingFootprint.Chebyshev(
                    tileX, tileY, w, h, building.TileX, building.TileY, building.FootprintW, building.FootprintH)
                <= BuildRadiusTiles) {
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
        return Query(grid, buildings, units, economy, playerId, originX, originY, footprint, footprint);
    }

    public static PlacementTile[] Query(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int originX,
        int originY,
        int width,
        int height) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        var tiles = new PlacementTile[w * h];
        var inRadius = InBuildRadius(buildings, playerId, originX, originY, w, h);
        var i = 0;
        for (var dy = 0; dy < h; dy++) {
            for (var dx = 0; dx < w; dx++) {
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
        return CanPlace(grid, buildings, units, economy, playerId, originX, originY, footprint, footprint, requireRadius, ignoreUnitId);
    }

    public static bool CanPlace(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int originX,
        int originY,
        int width,
        int height,
        bool requireRadius,
        int ignoreUnitId = 0) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        if (requireRadius && !InBuildRadius(buildings, playerId, originX, originY, w, h)) {
            return false;
        }

        for (var dy = 0; dy < h; dy++) {
            for (var dx = 0; dx < w; dx++) {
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
        return FindSpot(grid, buildings, units, economy, playerId, nearX, nearY, footprint, footprint);
    }

    public static (int X, int Y)? FindSpot(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int nearX,
        int nearY,
        int width,
        int height) {
        return FindSpot(grid, buildings, units, economy, playerId, nearX, nearY, width, height, requireShore: false);
    }

    public static (int X, int Y)? FindSpot(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int nearX,
        int nearY,
        int width,
        int height,
        bool requireShore) {
        for (var r = 0; r < BuildRadiusTiles + 4; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) {
                        continue;
                    }

                    var x = nearX + dx;
                    var y = nearY + dy;
                    if (!CanPlace(grid, buildings, units, economy, playerId, x, y, width, height, requireRadius: true)) {
                        continue;
                    }

                    if (requireShore && !grid.AdjacentWater(x, y, width, height)) {
                        continue;
                    }

                    return (x, y);
                }
            }
        }

        return null;
    }

    /// <summary>Search around every completed owned building so a growing base can still place.</summary>
    public static (int X, int Y)? FindSpotInBase(
        PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        EconomySystem economy,
        int playerId,
        int width,
        int height,
        bool requireShore) {
        foreach (var building in buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
                continue;
            }

            var hit = FindSpot(
                grid, buildings, units, economy, playerId,
                building.TileX, building.TileY, width, height, requireShore);
            if (hit is not null) {
                return hit;
            }
        }

        return null;
    }
}
