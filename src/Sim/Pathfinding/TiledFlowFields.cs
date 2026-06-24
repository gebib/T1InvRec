namespace T1InvRec.Sim.Pathfinding;

/*
 * File: src/Sim/Pathfinding/TiledFlowFields.cs
 *
 * One integration field per click. Every unit in the group reuses it. Sector
 * windows can come later for huge maps; prototype maps are one tile of that.
 */

/// <summary>Cached flow fields shared by every unit heading to the same click.</summary>
public sealed class TiledFlowFields {
    private readonly Dictionary<FieldKey, FlowField> _cache = new();

    public void Clear() => _cache.Clear();

    public FlowField For(
        PathGrid grid,
        RegionGraph regions,
        IReadOnlyList<int> regionPath,
        int tileX,
        int tileY,
        int anchorX,
        int anchorY) {
        _ = regions;
        _ = regionPath;
        _ = tileX;
        _ = tileY;
        return Cached(grid, anchorX, anchorY, 0, 0, grid.Width, grid.Height);
    }

    private FlowField Cached(PathGrid grid, int gx, int gy, int minX, int minY, int maxX, int maxY) {
        minX = Math.Clamp(minX, 0, grid.Width);
        minY = Math.Clamp(minY, 0, grid.Height);
        maxX = Math.Clamp(maxX, 0, grid.Width);
        maxY = Math.Clamp(maxY, 0, grid.Height);
        var key = new FieldKey(minX, minY, maxX, maxY, gx, gy);
        if (_cache.TryGetValue(key, out var field)) {
            return field;
        }

        field = new FlowField();
        field.Build(grid, gx, gy, minX, minY, maxX, maxY);
        _cache[key] = field;
        return field;
    }

    private readonly record struct FieldKey(int X0, int Y0, int X1, int Y1, int Gx, int Gy);
}
