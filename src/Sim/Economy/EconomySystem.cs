using T1InvRec.Data.Definitions;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Economy;

/*
 * File: src/Sim/Economy/EconomySystem.cs
 *
 * Per-player credits. Harvested ore is deposited at HQ for credits.
 */

/// <summary>Ore node remaining amount.</summary>
public sealed class OreNodeState {
    public int TileX;
    public int TileY;
    public int Remaining;
}

/// <summary>Credits + ore nodes.</summary>
public sealed class EconomySystem {
    private readonly int[] _credits = new int[8];
    public List<OreNodeState> Ore { get; } = [];

    public void SetCredits(int playerId, int amount) => _credits[playerId] = amount;
    public int Credits(int playerId) => _credits[playerId];

    public bool TrySpend(int playerId, int cost) {
        if (_credits[playerId] < cost) {
            return false;
        }

        _credits[playerId] -= cost;
        return true;
    }

    public void Add(int playerId, int amount) => _credits[playerId] += amount;

    public OreNodeState? NearestOre(int tileX, int tileY) {
        OreNodeState? best = null;
        var bestD = int.MaxValue;
        foreach (var node in Ore) {
            if (node.Remaining <= 0) {
                continue;
            }

            var d = Math.Abs(node.TileX - tileX) + Math.Abs(node.TileY - tileY);
            if (d < bestD) {
                bestD = d;
                best = node;
            }
        }

        return best;
    }

    public void LoadFromMap(IReadOnlyList<MapOreNode> nodes) {
        Ore.Clear();
        foreach (var node in nodes) {
            Ore.Add(new OreNodeState { TileX = node.X, TileY = node.Y, Remaining = node.Amount });
        }
    }
}
