namespace T1InvRec.Data.World;

/*
 * File: src/Data/World/WorldBounds.cs
 *
 * Cartesian AABB in meters. Simulation, pathfinding, camera clamp, and the editor
 * share this type. Screen rectangles are a projection of these bounds — never the source.
 */

/// <summary>Axis-aligned world rectangle in meters [Min, Max).</summary>
public readonly struct WorldBounds : IEquatable<WorldBounds> {
    public WorldBounds(int minX, int minY, int maxX, int maxY) {
        MinX = minX;
        MinY = minY;
        MaxX = Math.Max(minX, maxX);
        MaxY = Math.Max(minY, maxY);
    }

    public int MinX { get; }
    public int MinY { get; }
    public int MaxX { get; }
    public int MaxY { get; }
    public int Width => MaxX - MinX;
    public int Height => MaxY - MinY;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static WorldBounds FromTiles(int tileX, int tileY, int tileW, int tileH) {
        var m = WorldMetrics.MetersPerTile;
        var x = tileX * m;
        var y = tileY * m;
        return new WorldBounds(x, y, x + Math.Max(0, tileW) * m, y + Math.Max(0, tileH) * m);
    }

    public bool ContainsMeters(int x, int y) {
        return x >= MinX && y >= MinY && x < MaxX && y < MaxY;
    }

    public bool ContainsFixed(int worldX, int worldY) {
        return ContainsMeters(WorldCoords.FixedToMeters(worldX), WorldCoords.FixedToMeters(worldY));
    }

    public bool Equals(WorldBounds other) {
        return MinX == other.MinX && MinY == other.MinY && MaxX == other.MaxX && MaxY == other.MaxY;
    }

    public override bool Equals(object? obj) {
        return obj is WorldBounds other && Equals(other);
    }

    public override int GetHashCode() {
        return HashCode.Combine(MinX, MinY, MaxX, MaxY);
    }

    public static bool operator ==(WorldBounds a, WorldBounds b) => a.Equals(b);
    public static bool operator !=(WorldBounds a, WorldBounds b) => !a.Equals(b);

    public override string ToString() {
        return $"{Width}×{Height} m  ({MinX},{MinY})–({MaxX},{MaxY})";
    }
}
