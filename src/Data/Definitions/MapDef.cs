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
    public int Width { get; set; }
    public int Height { get; set; }
    public string Biome { get; set; } = "";
    public string Tileset { get; set; } = "";
    public string PaintPng { get; set; } = "";
    public string SourcePath { get; set; } = "";
    public List<MapSpawnDef> Spawns { get; set; } = [];
    public List<MapResourceNodeDef> Resources { get; set; } = [];
    public List<MapRectDef> WaterRects { get; set; } = [];
    public List<MapCellDef> BlockedTiles { get; set; } = [];
}

public sealed class MapSpawnDef {
    public int Slot { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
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
