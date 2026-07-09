using T1InvRec.Data.Definitions;

namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/PathGrid.cs
 *
 * Walkability grid from MapDef. Water, trees, and tiles outside the playable
 * world bounds are blocked for land units. Naval units walk water (and wrecked
 * bridges). Intact bridges are land. Cells currently match visual tiles (8 m).
 */

/// <summary>Navigation grid derived from map tiles and buildings.</summary>
public sealed class PathGrid {
    private readonly byte[] _kind;
    private readonly bool[] _bridgeDown;
    private readonly bool[] _blocked;
    private readonly bool[] _tree;

    public const byte KindLand = 0;
    public const byte KindWater = 1;
    public const byte KindBridge = 2;

    public PathGrid(MapDef map) {
        Width = map.Width;
        Height = map.Height;
        var n = Width * Height;
        _kind = new byte[n];
        _bridgeDown = new bool[n];
        _blocked = new bool[n];
        _tree = new bool[n];
        for (var y = 0; y < Height; y++) {
            for (var x = 0; x < Width; x++) {
                var i = y * Width + x;
                var t = map.TileAt(x, y);
                _kind[i] = t switch {
                    'W' => KindWater,
                    'B' => KindBridge,
                    _ => KindLand
                };
                if (!map.InPlayable(x, y) || t == 'T') {
                    _blocked[i] = true;
                }

                if (t == 'T') {
                    _tree[i] = true;
                }
            }
        }
    }

    public int Width { get; }
    public int Height { get; }

    public bool IsWater(int x, int y) => KindAt(x, y) == KindWater || (KindAt(x, y) == KindBridge && Down(x, y));

    public bool IsBridge(int x, int y) => KindAt(x, y) == KindBridge;

    public bool BridgeDown(int x, int y) => KindAt(x, y) == KindBridge && Down(x, y);

    public bool IsWalkable(int x, int y) => Passable(x, y, naval: false);

    public bool IsNavalWalkable(int x, int y) => Passable(x, y, naval: true);

    public bool Passable(int x, int y, bool naval) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return false;
        }

        var i = y * Width + x;
        if (_blocked[i] && _kind[i] != KindWater) {
            return false;
        }

        var kind = _kind[i];
        if (naval) {
            return kind == KindWater || (kind == KindBridge && _bridgeDown[i]);
        }

        if (kind == KindWater) {
            return false;
        }

        if (kind == KindBridge && _bridgeDown[i]) {
            return false;
        }

        return !_blocked[i];
    }

    public bool ClearTree(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return false;
        }

        var i = y * Width + x;
        if (!_tree[i]) {
            return false;
        }

        _tree[i] = false;
        _blocked[i] = false;
        return true;
    }

    public void SetBridgeDown(int x, int y, bool down) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return;
        }

        if (_kind[y * Width + x] == KindBridge) {
            _bridgeDown[y * Width + x] = down;
        }
    }

    /// <summary>Open ground from a to b, including no diagonal corner-cutting.</summary>
    public bool ClearLine(int x0, int y0, int x1, int y1, bool naval = false) {
        if (!Passable(x0, y0, naval) || !Passable(x1, y1, naval)) {
            return false;
        }

        var steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        if (steps <= 0) {
            return true;
        }

        var x = x0;
        var y = y0;
        for (var i = 1; i <= steps; i++) {
            var nx = x0 + (x1 - x0) * i / steps;
            var ny = y0 + (y1 - y0) * i / steps;
            if (nx != x && ny != y && (!Passable(nx, y, naval) || !Passable(x, ny, naval))) {
                return false;
            }

            if (!Passable(nx, ny, naval)) {
                return false;
            }

            x = nx;
            y = ny;
        }

        return true;
    }

    public void SetBlocked(int x, int y, int footprint, bool blocked) {
        SetBlocked(x, y, footprint, footprint, blocked);
    }

    public void SetBlocked(int x, int y, int width, int height, bool blocked) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        for (var dy = 0; dy < h; dy++) {
            for (var dx = 0; dx < w; dx++) {
                var tx = x + dx;
                var ty = y + dy;
                if ((uint)tx < (uint)Width && (uint)ty < (uint)Height) {
                    _blocked[ty * Width + tx] = blocked;
                }
            }
        }
    }

    public bool AdjacentWater(int x, int y, int width, int height) {
        var w = Math.Max(1, width);
        var h = Math.Max(1, height);
        for (var dy = -1; dy <= h; dy++) {
            for (var dx = -1; dx <= w; dx++) {
                if (dx >= 0 && dx < w && dy >= 0 && dy < h) {
                    continue;
                }

                var tx = x + dx;
                var ty = y + dy;
                if ((uint)tx >= (uint)Width || (uint)ty >= (uint)Height) {
                    continue;
                }

                if (_kind[ty * Width + tx] == KindWater) {
                    return true;
                }
            }
        }

        return false;
    }

    private byte KindAt(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return KindWater;
        }

        return _kind[y * Width + x];
    }

    private bool Down(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return false;
        }

        return _bridgeDown[y * Width + x];
    }
}
