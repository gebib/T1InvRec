using Microsoft.Xna.Framework;
using T1InvRec.Data.World;

namespace T1InvRec.Render.Camera;

/*
 * File: src/Render/Camera/IsometricCamera.cs
 *
 * 2:1 dimetric projection of a Cartesian world. Simulation lives in meters
 * (fixed-point); this camera only converts world → screen and screen → world.
 * +X is down-right, +Y is down-left. A square plot is a diamond on screen.
 */

/// <summary>Fixed-angle 2.5D dimetric camera (square world, 2:1 screen diamonds).</summary>
public sealed class IsometricCamera {
    public const int TileWidth = 128;
    public const int TileHeight = 64;
    public const int WorldPerTile = WorldMetrics.UnitsPerTile;

    public Vector2 Pan { get; set; }
    public float Zoom { get; set; } = 1f;

    /// <summary>Settings resolution versus 1920×1080. Window resize does not change this.</summary>
    public float ResolutionScale { get; set; } = 1f;

    /// <summary>User zoom × resolution scale. Use for projection and sprite size.</summary>
    public float ViewScale => Zoom * Math.Max(0.01f, ResolutionScale);

    /// <summary>Screen position of a tile's diamond center (before pan/zoom).</summary>
    public static Vector2 TileCenterScreen(int tileX, int tileY) {
        return TileSpaceToScreen(tileX + 0.5f, tileY + 0.5f);
    }

    public static Vector2 WorldToScreen(int worldX, int worldY) {
        return TileSpaceToScreen(worldX / (float)WorldPerTile, worldY / (float)WorldPerTile);
    }

    /// <summary>Window pixel → continuous tile space, then to fixed-point world (not a simulation step).</summary>
    public (int WorldX, int WorldY) ScreenToWorld(
        float sx,
        float sy,
        int viewportWidth,
        int viewportHeight) {
        var tile = ScreenToTileF(sx, sy, viewportWidth, viewportHeight);
        return (
            (int)MathF.Round(tile.X * WorldPerTile),
            (int)MathF.Round(tile.Y * WorldPerTile));
    }

    /// <summary>Projects a Cartesian world AABB (meters) to a view-space diamond.</summary>
    public Vector2[] WorldBoundsView(WorldBounds bounds, int viewportWidth, int viewportHeight) {
        var x0 = WorldCoords.MetersToFixed(bounds.MinX);
        var y0 = WorldCoords.MetersToFixed(bounds.MinY);
        var x1 = WorldCoords.MetersToFixed(bounds.MaxX);
        var y1 = WorldCoords.MetersToFixed(bounds.MaxY);
        return [
            WorldToView(x0, y0, viewportWidth, viewportHeight),
            WorldToView(x1, y0, viewportWidth, viewportHeight),
            WorldToView(x1, y1, viewportWidth, viewportHeight),
            WorldToView(x0, y1, viewportWidth, viewportHeight)
        ];
    }

    /// <summary>Linear 2:1 dimetric map of square tile space onto the screen.</summary>
    public static Vector2 TileSpaceToScreen(float tx, float ty) {
        var cx = tx - 0.5f;
        var cy = ty - 0.5f;
        return new Vector2(
            (cx - cy) * (TileWidth / 2f),
            (cx + cy + 1f) * (TileHeight / 2f));
    }

    /// <summary>Axis-aligned screen bounds of every tile diamond (for fit/minimap letterbox).</summary>
    public static (Vector2 Min, Vector2 Max) MapScreenBounds(int mapWidth, int mapHeight) {
        var w = Math.Max(0, mapWidth);
        var h = Math.Max(0, mapHeight);
        if (w == 0 || h == 0) {
            return (Vector2.Zero, Vector2.Zero);
        }

        var hw = TileWidth / 2f;
        var hh = TileHeight / 2f;
        return (new Vector2(-h * hw, 0f), new Vector2(w * hw, (w + h) * hh));
    }

    /// <summary>
    /// Outer vertices of the map diamond (red edge): north, east, south, west.
    /// </summary>
    public static Vector2[] MapLandDiamond(int mapWidth, int mapHeight) {
        var w = Math.Max(1, mapWidth);
        var h = Math.Max(1, mapHeight);
        var hw = TileWidth / 2f;
        var hh = TileHeight / 2f;
        return [
            TileCenterScreen(0, 0) + new Vector2(0f, -hh),
            TileCenterScreen(w - 1, 0) + new Vector2(hw, 0f),
            TileCenterScreen(w - 1, h - 1) + new Vector2(0f, hh),
            TileCenterScreen(0, h - 1) + new Vector2(-hw, 0f)
        ];
    }

    /// <summary>
    /// Diamond through the centers of the playable corner tiles (blue inner edge).
    /// </summary>
    public static Vector2[] PlayableLandDiamond(int x, int y, int width, int height) {
        var x0 = x;
        var y0 = y;
        var x1 = x + Math.Max(1, width) - 1;
        var y1 = y + Math.Max(1, height) - 1;
        return [
            TileCenterScreen(x0, y0),
            TileCenterScreen(x1, y0),
            TileCenterScreen(x1, y1),
            TileCenterScreen(x0, y1)
        ];
    }

    /// <summary>
    /// Axis-aligned rectangle through the centers of the outermost playable tiles.
    /// </summary>
    public static (Vector2 Min, Vector2 Max) PlayableScreenBounds(int x, int y, int width, int height) {
        var pts = PlayableLandDiamond(x, y, width, height);
        var min = pts[0];
        var max = pts[0];
        for (var i = 1; i < pts.Length; i++) {
            min = Vector2.Min(min, pts[i]);
            max = Vector2.Max(max, pts[i]);
        }

        return (min, max);
    }

    /// <summary>Zoom/pan so the full map diamond fits in the viewport.</summary>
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

    /// <summary>Undo pan/zoom: a pixel in the game window → map screen space (same space as MapScreenBounds).</summary>
    public Vector2 ViewToMapScreen(float vx, float vy, int viewportWidth, int viewportHeight) {
        return (new Vector2(vx, vy) - new Vector2(viewportWidth / 2f, viewportHeight / 2f)) / ViewScale + Pan;
    }

    /// <summary>
    /// Visible game window as an axis-aligned rect in map screen space.
    /// Aspect matches the monitor frame and does not squash while panning.
    /// </summary>
    public (Vector2 Min, Vector2 Max) VisibleMapScreenRect(
        int viewX,
        int viewY,
        int viewW,
        int viewH,
        int viewportWidth,
        int viewportHeight) {
        var a = ViewToMapScreen(viewX, viewY, viewportWidth, viewportHeight);
        var b = ViewToMapScreen(viewX + Math.Max(1, viewW), viewY + Math.Max(1, viewH), viewportWidth, viewportHeight);
        return (Vector2.Min(a, b), Vector2.Max(a, b));
    }

    public Vector2 ScreenToTileF(float sx, float sy, int viewportWidth, int viewportHeight) {
        var local = (new Vector2(sx, sy) - new Vector2(viewportWidth / 2f, viewportHeight / 2f)) / ViewScale + Pan;
        return ScreenPointToTileF(local.X, local.Y);
    }

    public (int tileX, int tileY) ScreenToTile(int sx, int sy, int viewportWidth, int viewportHeight) {
        var tile = ScreenToTileF(sx, sy, viewportWidth, viewportHeight);
        return ((int)MathF.Floor(tile.X), (int)MathF.Floor(tile.Y));
    }

    /// <summary>
    /// Tile-space quad of the game window (top-left, top-right, bottom-right, bottom-left).
    /// A screen rectangle is a rhombus in square tile space.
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
        var (minX, minY, maxX, maxY) = VisibleTileRange(viewX, viewY, viewW, viewH, viewportWidth, viewportHeight);
        return ((int)MathF.Floor(minX), (int)MathF.Floor(minY), (int)MathF.Ceiling(maxX), (int)MathF.Ceiling(maxY));
    }

    public (float MinX, float MinY, float MaxX, float MaxY) VisibleTileRange(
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

        return (minX, minY, maxX, maxY);
    }

    public Vector2[] MapOuterRectView(int mapWidth, int mapHeight, int viewportWidth, int viewportHeight) {
        return WorldBoundsView(WorldBounds.FromTiles(0, 0, mapWidth, mapHeight), viewportWidth, viewportHeight);
    }

    public Vector2[] MapPlayableRectView(
        int playableX,
        int playableY,
        int playableW,
        int playableH,
        int viewportWidth,
        int viewportHeight) {
        return WorldBoundsView(
            WorldBounds.FromTiles(playableX, playableY, playableW, playableH),
            viewportWidth,
            viewportHeight);
    }

    public void PanBy(Vector2 deltaScreen) {
        Pan += deltaScreen / ViewScale;
    }

    /// <summary>Center the view on a tile. Does not change zoom.</summary>
    public void LookAtTile(int tileX, int tileY) {
        Pan = TileCenterScreen(tileX, tileY);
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

    public static Vector2 ScreenPointToTileF(float sx, float sy) {
        var hw = TileWidth / 2f;
        var hh = TileHeight / 2f;
        var u = sx / hw;
        var v = sy / hh - 1f;
        var cx = (u + v) * 0.5f;
        var cy = (v - u) * 0.5f;
        return new Vector2(cx + 0.5f, cy + 0.5f);
    }
}
