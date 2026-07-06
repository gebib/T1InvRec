using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Production;

/*
 * File: src/Sim/Production/ProductionSystem.cs
 *
 * Advances construction and training. Units spawn beside the producer; finished buildings go to ReadyToPlace.
 */

/// <summary>Construction and production tick.</summary>
public sealed class ProductionSystem {
    public List<(int PlayerId, string DefId)> FinishedBuildings { get; } = [];
    public List<(int PlayerId, string DefId, FixedVector2 Position)> FinishedUnits { get; } = [];

    public void Tick(BuildingStore buildings, Func<int, bool>? lowPower = null) {
        FinishedBuildings.Clear();
        FinishedUnits.Clear();
        foreach (var building in buildings.Alive.ToArray()) {
            if (!building.Alive) {
                continue;
            }

            var stall = lowPower?.Invoke(building.PlayerId) == true;
            if (building.BuildRemaining > 0) {
                if (!stall || building.BuildRemaining % 2 == 0) {
                    building.BuildRemaining--;
                }
            }
        }
    }

    public static bool TrySpawnBeside(
        Pathfinding.PathGrid grid,
        BuildingStore buildings,
        UnitStore units,
        int playerId,
        string unitId,
        DefinitionRegistry data,
        out FixedVector2 spawn) {
        BuildingState? producer = null;
        foreach (var building in buildings.Alive) {
            if (building.PlayerId != playerId || !building.IsComplete) {
                continue;
            }

            if (data.Building(building.DefId).ProducesUnitIds.Contains(unitId)) {
                producer = building;
                break;
            }
        }

        if (producer is null) {
            spawn = default;
            return false;
        }

        spawn = FindSpawn(grid, units, producer.TileX, producer.TileY, producer.FootprintW, producer.FootprintH, data.Unit(unitId).IsNaval);
        return true;
    }

    private static FixedVector2 FindSpawn(Pathfinding.PathGrid grid, UnitStore units, int bx, int by, int width, int height, bool naval) {
        var start = Math.Max(1, Math.Max(width, height));
        for (var r = start; r < start + 8; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    var x = bx + dx;
                    var y = by + dy;
                    if ((naval ? grid.IsNavalWalkable(x, y) : grid.IsWalkable(x, y)) && !UnitOn(units, x, y)) {
                        return FixedVector2.FromTile(x, y);
                    }
                }
            }
        }

        return FixedVector2.FromTile(bx, by + 2);
    }

    private static bool UnitOn(UnitStore units, int x, int y) {
        foreach (var unit in units.Alive) {
            if (unit.Position.TileX == x && unit.Position.TileY == y) {
                return true;
            }
        }

        return false;
    }
}
