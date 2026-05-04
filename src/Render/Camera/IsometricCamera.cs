using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Camera;

/*
 * File: src/Render/Camera/IsometricCamera.cs
 *
 * Diamond isometric projection (2:1, FA2/RA2 style). An N×N tile map projects to a
 * parallelogram/rhombus on screen; FitMap frames that whole silhouette in the viewport.
 */

/// <summary>Fixed-angle 2.5D isometric camera.</summary>
public sealed class IsometricCamera {
    public const int TileWidth = 128;
    public const int TileHeight = 64;
    public const int WorldPerTile = 1024;

    public Vector2 Pan { get; set; }
    public float Zoom { get; set; } = 1f;

    /// <summary>Settings resolution versus 1920×1080. Window resize does not change this.</summary>
    public float ResolutionScale { get; set; } = 1f;

    /// <summary>User zoom × resolution scale. Use for projection and sprite size.</summary>
    public float ViewScale => Zoom * Math.Max(0.01f, ResolutionScale);

    public static Vector2 WorldToScreen(int worldX, int worldY) {
        var tx = worldX / (float)WorldPerTile;
        var ty = worldY / (float)WorldPerTile;
        return new Vector2(
            (tx - ty) * (TileWidth / 2f),
            (tx + ty) * (TileHeight / 2f));
    }

    /// <summary>
    /// Four corners of the map parallelogram in screen space (outer tile corners).
    /// Order: north, east, south, west of the iso silhouette.
    /// </summary>
    public static Vector2[] MapParallelogramCorners(int mapWidth, int mapHeight) {
        // Outer corners of the filled W×H tile rectangle (no missing bevel).
        return [
            WorldToScreen(0, 0),
            WorldToScreen(mapWidth * WorldPerTile, 0),
            WorldToScreen(mapWidth * WorldPerTile, mapHeight * WorldPerTile),
            WorldToScreen(0, mapHeight * WorldPerTile)
        ];
    }

    /// <summary>Axis-aligned bounds of the iso parallelogram (for FitMap / letterbox math).</summary>
    public static (Vector2 Min, Vector2 Max) MapScreenBounds(int mapWidth, int mapHeight) {
        var corners = MapParallelogramCorners(mapWidth, mapHeight);
        var min = corners[0];
        var max = corners[0];
        foreach (var c in corners) {
            min = Vector2.Min(min, c);
            max = Vector2.Max(max, c);
        }

        return (min, max);
    }

    /// <summary>Zoom/pan so the full map parallelogram fits in the viewport.</summary>
    public void FitMap(int mapWidth, int mapHeight, int viewportWidth, int viewportHeight, float padding = 0.92f) {
        var (min, max) = MapScreenBounds(mapWidth, mapHeight);
        var size = max - min;
        if (size.X < 1f || size.Y < 1f) {
            return;
        }

        Zoom = MathF.Min(viewportWidth / size.X, viewportHeight / size.Y) * padding;
        Pan = (min + max) * 0.5f;
    }

    public Vector2 WorldToView(int worldX, int worldY, int viewportWidth, int viewportHeight) {
        var screen = WorldToScreen(worldX, worldY);
        return (screen - Pan) * ViewScale + new Vector2(viewportWidth / 2f, viewportHeight / 2f);
    }

    public Vector2 ScreenToView(Vector2 screen, int viewportWidth, int viewportHeight) {
        return (screen - Pan) * ViewScale + new Vector2(viewportWidth / 2f, viewportHeight / 2f);
    }

    public Vector2 ScreenToTileF(float sx, float sy, int viewportWidth, int viewportHeight) {
        var local = (new Vector2(sx, sy) - new Vector2(viewportWidth / 2f, viewportHeight / 2f)) / ViewScale + Pan;
        var tx = local.X / (TileWidth / 2f);
        var ty = local.Y / (TileHeight / 2f);
        return new Vector2((ty + tx) / 2f, (ty - tx) / 2f);
    }

    public (int tileX, int tileY) ScreenToTile(int sx, int sy, int viewportWidth, int viewportHeight) {
        var tile = ScreenToTileF(sx, sy, viewportWidth, viewportHeight);
        return ((int)MathF.Floor(tile.X), (int)MathF.Floor(tile.Y));
    }

    /// <summary>
    /// Tile-space parallelogram of the game window (top-left, top-right, bottom-right, bottom-left).
    /// Iso is orthographic, so opposite sides stay equal — not a perspective trapezoid.
    /// </summary>
    public Vector2[] VisibleTileQuad(
        int viewX,
        int viewY,
        int viewW,
        int viewH,
        int viewportWidth,
        int viewportHeight) {
        var right = viewX + Math.Max(1, viewW);
        var bottom = viewY + Math.Max(1, viewH);
        return [
            ScreenToTileF(viewX, viewY, viewportWidth, viewportHeight),
            ScreenToTileF(right, viewY, viewportWidth, viewportHeight),
            ScreenToTileF(right, bottom, viewportWidth, viewportHeight),
            ScreenToTileF(viewX, bottom, viewportWidth, viewportHeight)
        ];
    }

    /// <summary>
    /// Axis-aligned tile range covered by a screen rectangle. Grows when the game
    /// screen is larger or zoomed out; independent of minimap thumbnail size.
    /// </summary>
    public (int MinX, int MinY, int MaxX, int MaxY) VisibleTileBounds(
        int viewX,
        int viewY,
        int viewW,
        int viewH,
        int viewportWidth,
        int viewportHeight) {
        var quad = VisibleTileQuad(viewX, viewY, viewW, viewH, viewportWidth, viewportHeight);
        var minX = quad[0].X;
        var minY = quad[0].Y;
        var maxX = quad[0].X;
        var maxY = quad[0].Y;
        for (var i = 1; i < quad.Length; i++) {
            minX = MathF.Min(minX, quad[i].X);
            minY = MathF.Min(minY, quad[i].Y);
            maxX = MathF.Max(maxX, quad[i].X);
            maxY = MathF.Max(maxY, quad[i].Y);
        }

        return ((int)MathF.Floor(minX), (int)MathF.Floor(minY), (int)MathF.Floor(maxX), (int)MathF.Floor(maxY));
    }

    /// <summary>Map parallelogram corners transformed into viewport pixels.</summary>
    public Vector2[] MapParallelogramView(int mapWidth, int mapHeight, int viewportWidth, int viewportHeight) {
        var corners = MapParallelogramCorners(mapWidth, mapHeight);
        var view = new Vector2[4];
        for (var i = 0; i < 4; i++) {
            view[i] = ScreenToView(corners[i], viewportWidth, viewportHeight);
        }

        return view;
    }

    /// <summary>Inset parallelogram toward center (playable indicator).</summary>
    public Vector2[] MapPlayableParallelogramView(
        int mapWidth,
        int mapHeight,
        int viewportWidth,
        int viewportHeight,
        float insetFraction = 0.04f) {
        var outer = MapParallelogramView(mapWidth, mapHeight, viewportWidth, viewportHeight);
        var center = (outer[0] + outer[1] + outer[2] + outer[3]) * 0.25f;
        var inset = Math.Clamp(insetFraction, 0.01f, 0.2f);
        var inner = new Vector2[4];
        for (var i = 0; i < 4; i++) {
            inner[i] = Vector2.Lerp(outer[i], center, inset);
        }

        return inner;
    }

    public void PanBy(Vector2 deltaScreen) {
        Pan += deltaScreen / ViewScale;
    }

    /// <summary>Center the view on a tile. Does not change zoom.</summary>
    public void LookAtTile(int tileX, int tileY) {
        Pan = WorldToScreen(tileX * WorldPerTile + WorldPerTile / 2, tileY * WorldPerTile + WorldPerTile / 2);
    }

    /// <summary>Keeps the view center on a map tile so the camera cannot leave the map.</summary>
    public void ClampToMap(int mapWidth, int mapHeight, int viewportWidth, int viewportHeight) {
        if (mapWidth <= 0 || mapHeight <= 0) {
            return;
        }

        var (tx, ty) = ScreenToTile(viewportWidth / 2, viewportHeight / 2, viewportWidth, viewportHeight);
        var cx = Math.Clamp(tx, 0, mapWidth - 1);
        var cy = Math.Clamp(ty, 0, mapHeight - 1);
        if (cx == tx && cy == ty) {
            return;
        }

        LookAtTile(cx, cy);
    }
}
