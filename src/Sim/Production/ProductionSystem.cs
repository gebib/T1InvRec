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

    public void Tick(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        Pathfinding.PathGrid grid,
        Func<int, bool>? lowPower = null) {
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

                continue;
            }

            if (building.ProductionDefId is null) {
                continue;
            }

            if (stall && building.ProductionRemaining % 2 == 1) {
                continue;
            }

            building.ProductionRemaining--;
            if (building.ProductionRemaining > 0) {
                continue;
            }

            var id = building.ProductionDefId;
            building.ProductionDefId = null;
            if (data.HasUnit(id)) {
                var def = data.Unit(id);
                var spawn = FindSpawn(grid, building.TileX, building.TileY, def.Radius);
                units.Create(building.PlayerId, def.Id, spawn, def.MaxHp);
                FinishedUnits.Add((building.PlayerId, def.Id, spawn));
            } else if (data.HasBuilding(id)) {
                FinishedBuildings.Add((building.PlayerId, id));
            }
        }
    }

    private static FixedVector2 FindSpawn(Pathfinding.PathGrid grid, int bx, int by, int _) {
        for (var r = 2; r < 6; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    var x = bx + dx;
                    var y = by + dy;
                    if (grid.IsWalkable(x, y)) {
                        return FixedVector2.FromTile(x, y);
                    }
                }
            }
        }

        return FixedVector2.FromTile(bx, by + 2);
    }
}
