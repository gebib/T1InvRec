using Microsoft.Xna.Framework;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.World;

namespace T1InvRec.Render.Camera;

/*
 * File: src/Render/Camera/IsometricCamera.cs
 *
 * C&C-style rectangular field: 2:1 diamond tiles packed on a Cartesian screen
 * lattice (+X right, +Y down). The map silhouette is a rectangle with a sawtooth
 * fringe, not one large rotated diamond. Simulation stays in meters; this camera
 * only converts world ↔ screen. The blue line through edge-tile centers is the
 * pan limit so the full window, including pixels under the HUD, stays on the map.
 */

/// <summary>Fixed-angle 2.5D camera: diamond tiles, rectangular map, inner scroll clamp.</summary>
public sealed class IsometricCamera {
    public const int TileWidth = 128;
    public const int TileHeight = 64;
    public const int WorldPerTile = WorldMetrics.UnitsPerTile;

    public Vector2 Pan { get; set; }
    public float Zoom { get; set; } = 1f;

    /// <summary>Kept at 1. World sprites stay 1:1; a larger back buffer shows more map, not a zoom.</summary>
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

    /// <summary>Projects a Cartesian world AABB (meters) to a view-space rectangle.</summary>
    public Vector2[] WorldBoundsView(WorldBounds bounds, int viewportWidth, int viewportHeight) {
        var a = WorldToScreen(WorldCoords.MetersToFixed(bounds.MinX), WorldCoords.MetersToFixed(bounds.MinY));
        var b = WorldToScreen(WorldCoords.MetersToFixed(bounds.MaxX), WorldCoords.MetersToFixed(bounds.MaxY));
        return MapRectView((Vector2.Min(a, b), Vector2.Max(a, b)), viewportWidth, viewportHeight);
    }

    /// <summary>
    /// Diamond tiles on a Cartesian lattice: +X is screen-right, +Y is screen-down.
    /// A W×H map fills a rectangle (about 2:1 for a square tile count).
    /// </summary>
    public static Vector2 TileSpaceToScreen(float tx, float ty) {
        return new Vector2(tx * (TileWidth / 2f), ty * (TileHeight / 2f));
    }

    /// <summary>Axis-aligned screen bounds of every tile diamond, including the sawtooth fringe (red edge).</summary>
    public static (Vector2 Min, Vector2 Max) MapScreenBounds(int mapWidth, int mapHeight) {
        var w = Math.Max(0, mapWidth);
        var h = Math.Max(0, mapHeight);
        if (w == 0 || h == 0) {
            return (Vector2.Zero, Vector2.Zero);
        }

        var hw = TileWidth / 2f;
        var hh = TileHeight / 2f;
        var min = TileCenterScreen(0, 0) - new Vector2(hw, hh);
        var max = TileCenterScreen(w - 1, h - 1) + new Vector2(hw, hh);
        return (min, max);
    }

    /// <summary>Outer red rectangle: AABB of all ground diamonds (sawtooth sits on this edge).</summary>
    public static Vector2[] MapLandRect(int mapWidth, int mapHeight) {
        return RectCorners(MapScreenBounds(mapWidth, mapHeight));
    }

    /// <summary>Blue inner rectangle through the centers of the outermost playable tiles.</summary>
    public static Vector2[] PlayableLandRect(int x, int y, int width, int height) {
        return RectCorners(PlayableScreenBounds(x, y, width, height));
    }

    /// <summary>
    /// Axis-aligned rectangle through the centers of the outermost playable tiles.
    /// This is the blue inner line: as close to the red land AABB as a rectangle
    /// can sit without leaving the centers of the edge tiles.
    /// </summary>
    public static (Vector2 Min, Vector2 Max) PlayableScreenBounds(int x, int y, int width, int height) {
        var x0 = x;
        var y0 = y;
        var x1 = x + Math.Max(1, width) - 1;
        var y1 = y + Math.Max(1, height) - 1;
        var a = TileCenterScreen(x0, y0);
        var b = TileCenterScreen(x1, y1);
        return (Vector2.Min(a, b), Vector2.Max(a, b));
    }

    /// <summary>Blue scroll limit: centers of the map's outermost tiles.</summary>
    public static (Vector2 Min, Vector2 Max) ScrollScreenBounds(int mapWidth, int mapHeight) {
        return PlayableScreenBounds(0, 0, Math.Max(1, mapWidth), Math.Max(1, mapHeight));
    }

    /// <summary>Outer red land AABB, or the blue edge-tile-center rectangle.</summary>
    public static (Vector2 Min, Vector2 Max) CameraPanBounds(int mapWidth, int mapHeight, bool panUnbound) {
        return panUnbound ? MapScreenBounds(mapWidth, mapHeight) : ScrollScreenBounds(mapWidth, mapHeight);
    }

    /// <summary>Zoom/pan so the map's screen AABB fits in the viewport.</summary>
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

    /// <summary>
    /// Integer framebuffer pixels. Interpolated unit XY otherwise sits on half-pixels
    /// and LinearClamp smears the sprite (fast movers and high game speed).
    /// </summary>
    public static Vector2 SnapSprite(Vector2 view) {
        return new Vector2(MathF.Round(view.X), MathF.Round(view.Y));
    }

    public Vector2 UnitToView(int worldX, int worldY, int viewportWidth, int viewportHeight) {
        return SnapSprite(WorldToView(worldX, worldY, viewportWidth, viewportHeight));
    }

    public Vector2 ScreenToView(Vector2 screen, int viewportWidth, int viewportHeight) {
        return (screen - Pan) * ViewScale + new Vector2(viewportWidth / 2f, viewportHeight / 2f);
    }

    public Vector2[] MapRectView((Vector2 Min, Vector2 Max) bounds, int viewportWidth, int viewportHeight) {
        return [
            ScreenToView(new Vector2(bounds.Min.X, bounds.Min.Y), viewportWidth, viewportHeight),
            ScreenToView(new Vector2(bounds.Max.X, bounds.Min.Y), viewportWidth, viewportHeight),
            ScreenToView(new Vector2(bounds.Max.X, bounds.Max.Y), viewportWidth, viewportHeight),
            ScreenToView(new Vector2(bounds.Min.X, bounds.Max.Y), viewportWidth, viewportHeight)
        ];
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
        return MapRectView(MapScreenBounds(mapWidth, mapHeight), viewportWidth, viewportHeight);
    }

    public Vector2[] MapScrollLimitView(int mapWidth, int mapHeight, int viewportWidth, int viewportHeight) {
        return MapRectView(ScrollScreenBounds(mapWidth, mapHeight), viewportWidth, viewportHeight);
    }

    public void PanBy(Vector2 deltaScreen) {
        Pan += deltaScreen / ViewScale;
    }

    /// <summary>Center the view on a tile. Does not change zoom.</summary>
    public void LookAtTile(int tileX, int tileY) {
        Pan = TileCenterScreen(tileX, tileY);
    }

    /// <summary>
    /// Keeps the full game window inside the pan limit, including pixels under the HUD.
    /// Blue (edge-tile centers) by default; outer red land when <paramref name="panUnbound"/> is true.
    /// </summary>
    public void ClampToMap(
        MapDef map,
        int viewportWidth,
        int viewportHeight,
        bool panUnbound = false) {
        if (map is null) {
            return;
        }

        ClampToMap(map.Width, map.Height, viewportWidth, viewportHeight, panUnbound);
    }

    public void ClampToMap(
        int mapWidth,
        int mapHeight,
        int viewportWidth,
        int viewportHeight,
        bool panUnbound = false) {
        if (mapWidth <= 0 || mapHeight <= 0 || viewportWidth <= 0 || viewportHeight <= 0) {
            return;
        }

        var (pmin, pmax) = CameraPanBounds(mapWidth, mapHeight, panUnbound);
        ClampVisibleTo(pmin, pmax, new Rectangle(0, 0, viewportWidth, viewportHeight), viewportWidth, viewportHeight);
    }

    public static Vector2 ScreenPointToTileF(float sx, float sy) {
        return new Vector2(sx / (TileWidth / 2f), sy / (TileHeight / 2f));
    }

    private void ClampVisibleTo(
        Vector2 pmin,
        Vector2 pmax,
        Rectangle view,
        int viewportWidth,
        int viewportHeight) {
        var playW = pmax.X - pmin.X;
        var playH = pmax.Y - pmin.Y;
        if (playW < 1f || playH < 1f) {
            return;
        }

        var viewW = Math.Max(1, view.Width);
        var viewH = Math.Max(1, view.Height);
        var minScale = MathF.Max(viewW / playW, viewH / playH);
        if (ViewScale < minScale) {
            Zoom = minScale / Math.Max(0.01f, ResolutionScale);
        }

        var (vmin, vmax) = VisibleMapScreenRect(view.X, view.Y, viewW, viewH, viewportWidth, viewportHeight);
        Pan += new Vector2(
            ShiftToLimit(vmin.X, vmax.X, pmin.X, pmax.X),
            ShiftToLimit(vmin.Y, vmax.Y, pmin.Y, pmax.Y));
    }

    private static float ShiftToLimit(float visMin, float visMax, float limitMin, float limitMax) {
        var visSize = visMax - visMin;
        var limitSize = limitMax - limitMin;
        if (visSize >= limitSize - 0.01f) {
            return (limitMin + limitMax) * 0.5f - (visMin + visMax) * 0.5f;
        }

        if (visMin < limitMin) {
            return limitMin - visMin;
        }

        if (visMax > limitMax) {
            return limitMax - visMax;
        }

        return 0f;
    }

    private static Vector2[] RectCorners((Vector2 Min, Vector2 Max) bounds) {
        return [
            new Vector2(bounds.Min.X, bounds.Min.Y),
            new Vector2(bounds.Max.X, bounds.Min.Y),
            new Vector2(bounds.Max.X, bounds.Max.Y),
            new Vector2(bounds.Min.X, bounds.Max.Y)
        ];
    }
}
