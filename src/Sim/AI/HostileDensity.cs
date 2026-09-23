using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.AI;

/*
 * One pass over living hostiles, then O(radius²) lookups.
 * Replaces HostileScore / BlastScore which scanned every unit for every candidate (O(N²)).
 */

/// <summary>Tile-counted hostile occupancy for AI targeting.</summary>
public sealed class HostileDensity {
    private int[] _cells = [];

    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Hostiles { get; private set; }

    public void Rebuild(
        int width,
        int height,
        int playerId,
        UnitStore units,
        BuildingStore buildings,
        Simulation sim) {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        var n = width * height;
        if (_cells.Length < n) {
            _cells = new int[n];
        } else {
            Array.Clear(_cells, 0, n);
        }

        Width = width;
        Height = height;
        Hostiles = 0;

        foreach (var unit in units.Alive) {
            if (unit.WreckTicks > 0 || unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId)) {
                continue;
            }

            Stamp(unit.Position.TileX, unit.Position.TileY, 1);
            Hostiles++;
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId)) {
                continue;
            }

            Stamp(building.TileX, building.TileY, 2);
            Hostiles++;
        }
    }

    public int Score(int tileX, int tileY, int radius) {
        var r = Math.Max(0, radius);
        var x0 = Math.Max(0, tileX - r);
        var y0 = Math.Max(0, tileY - r);
        var x1 = Math.Min(Width - 1, tileX + r);
        var y1 = Math.Min(Height - 1, tileY + r);
        var sum = 0;
        for (var y = y0; y <= y1; y++) {
            var row = y * Width;
            for (var x = x0; x <= x1; x++) {
                sum += _cells[row + x];
            }
        }

        return sum;
    }

    public int ScoreAtWorld(FixedVector2 origin, int radiusTiles) {
        return Score(origin.TileX, origin.TileY, radiusTiles);
    }

    private void Stamp(int tileX, int tileY, int weight) {
        if ((uint)tileX >= (uint)Width || (uint)tileY >= (uint)Height) {
            return;
        }

        _cells[tileY * Width + tileX] += weight;
    }
}
