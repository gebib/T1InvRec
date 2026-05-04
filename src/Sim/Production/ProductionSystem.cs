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

    public static FixedVector2 SpawnBeside(Pathfinding.PathGrid grid, BuildingStore buildings, int playerId, string unitId, DefinitionRegistry data) {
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

        producer ??= buildings.FindHq(playerId);
        if (producer is null) {
            return FixedVector2.FromTile(0, 0);
        }

        return FindSpawn(grid, producer.TileX, producer.TileY, producer.FootprintW, producer.FootprintH);
    }

    private static FixedVector2 FindSpawn(Pathfinding.PathGrid grid, int bx, int by, int width, int height) {
        var start = Math.Max(1, Math.Max(width, height));
        for (var r = start; r < start + 6; r++) {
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
