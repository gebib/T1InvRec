using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;

namespace T1InvRec.Sim.Economy;

/// <summary>Map resource node remaining amount.</summary>
public sealed class OreNodeState {
    public int TileX;
    public int TileY;
    public int Remaining;
    public string Kind = "ore";
}

/// <summary>Credits + faction stocks + map nodes.</summary>
public sealed class EconomySystem {
    private readonly int[] _credits = new int[8];
    private readonly int[] _ore = new int[8];
    private readonly int[] _oil = new int[8];
    private readonly int[] _water = new int[8];
    private readonly int[] _specimens = new int[8];
    private readonly int[] _geo = new int[8];
    public List<OreNodeState> Ore { get; } = [];

    public void SetCredits(int playerId, int amount) => _credits[playerId] = amount;
    public void SetOre(int playerId, int amount) => _ore[playerId] = amount;
    public void SetOil(int playerId, int amount) => _oil[playerId] = amount;
    public void SetWater(int playerId, int amount) => _water[playerId] = amount;
    public void SetSpecimens(int playerId, int amount) => _specimens[playerId] = amount;
    public void SetGeo(int playerId, int amount) => _geo[playerId] = amount;
    public int Credits(int playerId) => _credits[playerId];
    public int OreStock(int playerId) => _ore[playerId];
    public int Oil(int playerId) => _oil[playerId];
    public int Water(int playerId) => _water[playerId];
    public int Specimens(int playerId) => _specimens[playerId];
    public int Geo(int playerId) => _geo[playerId];

    /// <summary>Set every player stock (credits, ore, oil, water, specimens, geo).</summary>
    public void FillAll(int playerId, int amount) {
        _credits[playerId] = amount;
        _ore[playerId] = amount;
        _oil[playerId] = amount;
        _water[playerId] = amount;
        _specimens[playerId] = amount;
        _geo[playerId] = amount;
    }

    public bool TrySpend(int playerId, int credits) {
        return TrySpend(playerId, new ResourceCost { Credits = credits }, FactionId.NAAF);
    }

    public bool TrySpend(int playerId, ResourceCost cost, FactionId faction) {
        var credits = faction == FactionId.UFO_Kethrani ? 0 : cost.Credits;
        var ore = cost.Ore + (faction == FactionId.UFO_Kethrani && cost.Credits > 0 && cost.Ore == 0 ? cost.Credits : 0);
        if (_credits[playerId] < credits
            || _ore[playerId] < ore
            || _water[playerId] < cost.Water
            || _specimens[playerId] < cost.Specimens
            || _geo[playerId] < cost.Geo) {
            return false;
        }

        _credits[playerId] -= credits;
        _ore[playerId] -= ore;
        _water[playerId] -= cost.Water;
        _specimens[playerId] -= cost.Specimens;
        _geo[playerId] -= cost.Geo;
        return true;
    }

    public void Add(int playerId, int amount) => _credits[playerId] += amount;

    public void Refund(int playerId, ResourceCost cost, FactionId faction) {
        var credits = faction == FactionId.UFO_Kethrani ? 0 : cost.Credits;
        var ore = cost.Ore + (faction == FactionId.UFO_Kethrani && cost.Credits > 0 && cost.Ore == 0 ? cost.Credits : 0);
        _credits[playerId] += credits;
        _ore[playerId] += ore;
        _water[playerId] += cost.Water;
        _specimens[playerId] += cost.Specimens;
        _geo[playerId] += cost.Geo;
    }

    public void Deposit(int playerId, string kind, int amount, FactionId faction) {
        if (amount <= 0) {
            return;
        }

        switch (kind) {
            case "oil":
                _oil[playerId] += amount;
                if (faction != FactionId.UFO_Kethrani) {
                    _credits[playerId] += amount * 2;
                }

                break;
            case "water":
                _water[playerId] += amount;
                break;
            case "geo":
                _geo[playerId] += amount;
                break;
            default:
                _ore[playerId] += amount;
                if (faction != FactionId.UFO_Kethrani) {
                    _credits[playerId] += amount;
                }

                break;
        }
    }

    public OreNodeState? NearestOre(int tileX, int tileY) => NearestNode(tileX, tileY, null);

    public OreNodeState? NearestNode(int tileX, int tileY, string? kind) {
        OreNodeState? best = null;
        var bestD = int.MaxValue;
        foreach (var node in Ore) {
            if (node.Remaining <= 0) {
                continue;
            }

            if (kind is not null && !string.Equals(node.Kind, kind, StringComparison.OrdinalIgnoreCase)) {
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
            Ore.Add(new OreNodeState {
                TileX = node.X,
                TileY = node.Y,
                Remaining = node.Amount,
                Kind = string.IsNullOrWhiteSpace(node.Type) ? "ore" : node.Type
            });
        }
    }
}
