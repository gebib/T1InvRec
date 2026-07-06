using T1InvRec.Data.Definitions;
using T1InvRec.Sim.Pathfinding;

namespace T1InvRec.Sim.Stores;

/// <summary>One map bridge tile that can be damaged and engineer-repaired.</summary>
public sealed class BridgeState {
    public int TileX;
    public int TileY;
    public int Hp;
    public int MaxHp = 400;
    public bool Intact => Hp > 0;
}

/// <summary>Bridge HP overlay for PathGrid 'B' tiles.</summary>
public sealed class BridgeStore {
    public const int DefaultHp = 400;
    private readonly List<BridgeState> _all = [];

    public IReadOnlyList<BridgeState> All => _all;

    public void Load(MapDef map, PathGrid grid) {
        _all.Clear();
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                if (map.TileAt(x, y) != 'B') {
                    continue;
                }

                _all.Add(new BridgeState { TileX = x, TileY = y, Hp = DefaultHp, MaxHp = DefaultHp });
                grid.SetBridgeDown(x, y, false);
            }
        }
    }

    public BridgeState? At(int tileX, int tileY) {
        foreach (var bridge in _all) {
            if (bridge.TileX == tileX && bridge.TileY == tileY) {
                return bridge;
            }
        }

        return null;
    }

    public void ApplyDamage(PathGrid grid, int tileX, int tileY, int damage) {
        var bridge = At(tileX, tileY);
        if (bridge is null || damage <= 0) {
            return;
        }

        bridge.Hp = Math.Max(0, bridge.Hp - damage);
        grid.SetBridgeDown(bridge.TileX, bridge.TileY, !bridge.Intact);
    }

    public bool Repair(PathGrid grid, int tileX, int tileY) {
        var bridge = At(tileX, tileY);
        if (bridge is null || bridge.Hp >= bridge.MaxHp) {
            return false;
        }

        bridge.Hp = bridge.MaxHp;
        grid.SetBridgeDown(bridge.TileX, bridge.TileY, false);
        return true;
    }
}
