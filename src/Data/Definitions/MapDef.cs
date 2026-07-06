namespace T1InvRec.Data.Definitions;

/// <summary>
///     Runtime map. Tile paint can stay empty until PT-09; spawns and resources must load now.
/// </summary>
public sealed class MapDef {
    public string Id { get; set; } = "";
    /// <summary>
    ///     Authoritative map name from the map file. Maps (shipped or user-made) are not localized.
    /// </summary>
    public string DisplayName { get; set; } = "";
    public string DisplayNameKey { get; set; } = "";
    public string ShownName => string.IsNullOrWhiteSpace(DisplayName) ? Id : DisplayName;
    /// <summary>East–west tile count of the square top-down grid (not screen pixels).</summary>
    public int Width { get; set; }
    /// <summary>North–south tile count of the square top-down grid (not screen pixels).</summary>
    public int Height { get; set; }
    /// <summary>Playable rectangle in tiles. Width/height 0 means the whole map is playable.</summary>
    /// <remarks>World-meter AABBs are <see cref="T1InvRec.Data.World.MapWorldLayout"/>.</remarks>
    public int PlayableX { get; set; }
    public int PlayableY { get; set; }
    public int PlayableW { get; set; }
    public int PlayableH { get; set; }
    public string Biome { get; set; } = "";
    public string Tileset { get; set; } = "";
    public string PaintPng { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public List<MapSpawnDef> Spawns { get; set; } = [];
    public List<MapResourceNodeDef> Resources { get; set; } = [];
    public List<MapRectDef> WaterRects { get; set; } = [];
    public List<MapRectDef> DirtRects { get; set; } = [];
    /// <summary>Roads stamped as dirt (separate from authored dirtRects).</summary>
    public List<MapRectDef> RoadRects { get; set; } = [];
    /// <summary>Bridge decks over water. Stamped after water so they stay walkable land.</summary>
    public List<MapRectDef> BridgeRects { get; set; } = [];
    /// <summary>Extra water tiles for non-rectangular lakes and rivers.</summary>
    public List<MapCellDef> WaterCells { get; set; } = [];
    /// <summary>Extra dirt tiles for roads and tracks that are not axis-aligned boxes.</summary>
    public List<MapCellDef> DirtCells { get; set; } = [];
    public List<MapCellDef> BlockedTiles { get; set; } = [];

    private char[]? _tiles;

    public IReadOnlyList<MapOreNode> Ore {
        get {
            var nodes = new List<MapOreNode>();
            foreach (var resource in Resources) {
                if (resource.Type is "ore" or "oil" or "water" or "geo") {
                    nodes.Add(new MapOreNode {
                        X = resource.X,
                        Y = resource.Y,
                        Amount = 2500,
                        Type = resource.Type
                    });
                }
            }

            return nodes;
        }
    }

    public bool HasPlayableRect => PlayableW > 0 && PlayableH > 0;

    public bool InPlayable(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return false;
        }

        if (!HasPlayableRect) {
            return true;
        }

        return x >= PlayableX && y >= PlayableY && x < PlayableX + PlayableW && y < PlayableY + PlayableH;
    }

    public char TileAt(int x, int y) {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) {
            return 'W';
        }

        EnsureTiles();
        return _tiles![y * Width + x];
    }

    public (int X, int Y) LandCell(int x, int y) {
        if (TileAt(x, y) is not 'W' and not 'T') {
            return (x, y);
        }

        for (var r = 1; r < 24; r++) {
            for (var dy = -r; dy <= r; dy++) {
                for (var dx = -r; dx <= r; dx++) {
                    var tx = x + dx;
                    var ty = y + dy;
                    if (TileAt(tx, ty) is not 'W' and not 'T') {
                        return (tx, ty);
                    }
                }
            }
        }

        return (Math.Clamp(x, 0, Math.Max(0, Width - 1)), Math.Clamp(y, 0, Math.Max(0, Height - 1)));
    }

    private void EnsureTiles() {
        if (_tiles is not null) {
            return;
        }

        var w = Math.Max(1, Width);
        var h = Math.Max(1, Height);
        _tiles = new char[w * h];
        Array.Fill(_tiles, 'G');
        foreach (var rect in DirtRects) {
            StampRect(rect, 'D');
        }

        foreach (var rect in RoadRects) {
            StampRect(rect, 'D');
        }

        foreach (var cell in DirtCells) {
            StampCell(cell, 'D');
        }

        foreach (var rect in WaterRects) {
            StampRect(rect, 'W');
        }

        foreach (var cell in WaterCells) {
            StampCell(cell, 'W');
        }

        foreach (var rect in BridgeRects) {
            StampRect(rect, 'B');
        }

        foreach (var cell in BlockedTiles) {
            StampCell(cell, 'T', skip: 'W');
        }
    }

    private void StampRect(MapRectDef rect, char tile) {
        var w = Math.Max(1, Width);
        var h = Math.Max(1, Height);
        var x0 = Math.Clamp(rect.X, 0, w);
        var y0 = Math.Clamp(rect.Y, 0, h);
        var x1 = Math.Clamp(rect.X + Math.Max(0, rect.W), 0, w);
        var y1 = Math.Clamp(rect.Y + Math.Max(0, rect.H), 0, h);
        for (var y = y0; y < y1; y++) {
            for (var x = x0; x < x1; x++) {
                _tiles![y * w + x] = tile;
            }
        }
    }

    private void StampCell(MapCellDef cell, char tile, char? skip = null) {
        var w = Math.Max(1, Width);
        var h = Math.Max(1, Height);
        if ((uint)cell.X >= (uint)w || (uint)cell.Y >= (uint)h) {
            return;
        }

        var i = cell.Y * w + cell.X;
        if (skip is not null && _tiles![i] == skip) {
            return;
        }

        _tiles![i] = tile;
    }
}

public sealed class MapSpawnDef {
    public int Slot { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Player => Slot;
}

public sealed class MapOreNode {
    public int X { get; set; }
    public int Y { get; set; }
    public int Amount { get; set; } = 2500;
    public string Type { get; set; } = "ore";
}

public sealed class MapResourceNodeDef {
    public string Type { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class MapRectDef {
    public int X { get; set; }
    public int Y { get; set; }
    public int W { get; set; }
    public int H { get; set; }
}

public sealed class MapCellDef {
    public int X { get; set; }
    public int Y { get; set; }
}
