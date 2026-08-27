using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.FogOfWar;

/*
 * File: src/Sim/FogOfWar/FogOfWarSystem.cs
 *
 * Chebyshev vision. Once revealed, a tile stays fully visible forever (no return to black).
 * Unit scans are TickBucket-strided so 300 units do not all flood Reveal on the same tick.
 * Buildings (few, large radius) still run every tick.
 */

/// <summary>Updates permanent explored fog from living friendly entities.</summary>
public sealed class FogOfWarSystem {
    public void Tick(FogGrid grid, DefinitionRegistry data, UnitStore units, BuildingStore buildings, int tick) {
        // Do not Clear — explored tiles remain bright.
        foreach (var unit in units.Alive) {
            if (unit.WreckTicks > 0) {
                continue;
            }

            var tx = unit.Position.TileX;
            var ty = unit.Position.TileY;
            if (tx == unit.FogTileX && ty == unit.FogTileY) {
                continue;
            }

            if (!TickBucket.Due(tick, unit.Id.Value, TickBucket.VisionStride)) {
                continue;
            }

            var range = Math.Max(1, data.Unit(unit.DefId).VisionTiles);
            Reveal(grid, unit.PlayerId, tx, ty, range);
            unit.FogTileX = tx;
            unit.FogTileY = ty;
        }

        foreach (var building in buildings.Alive) {
            if (!building.IsComplete) {
                continue;
            }

            var range = Math.Max(1, data.Building(building.DefId).VisionTiles);
            var cx = building.TileX + (Math.Max(1, building.FootprintW) - 1) / 2;
            var cy = building.TileY + (Math.Max(1, building.FootprintH) - 1) / 2;
            Reveal(grid, building.PlayerId, cx, cy, range);
        }
    }

    private static void Reveal(FogGrid grid, int playerId, int cx, int cy, int range) {
        for (var dy = -range; dy <= range; dy++) {
            for (var dx = -range; dx <= range; dx++) {
                grid.SetVisible(playerId, cx + dx, cy + dy);
            }
        }
    }
}
