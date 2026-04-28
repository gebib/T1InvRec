namespace T1InvRec.Data.Input;

/// <summary>Maps a minimap click to a map tile.</summary>
public static class MinimapPick {
    public static (int TileX, int TileY) TileAt(float u, float v, int mapWidth, int mapHeight) {
        var tx = (int)MathF.Floor(Math.Clamp(u, 0f, 0.999f) * Math.Max(1, mapWidth));
        var ty = (int)MathF.Floor(Math.Clamp(v, 0f, 0.999f) * Math.Max(1, mapHeight));
        return (tx, ty);
    }
}
