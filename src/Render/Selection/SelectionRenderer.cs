using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Gameplay;
using T1InvRec.Render.Camera;
using T1InvRec.Data.World;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Selection;

/*
 * File: src/Render/Selection/SelectionRenderer.cs
 *
 * Minimap: rectangular map thumbnail + camera frame with the same aspect as the game window.
 */

/// <summary>Draws a C&C-style rectangular minimap into a screen rectangle.</summary>
public sealed class MinimapRenderer {
    private bool[] _stamp = [];
    private int _stampW;
    private int _stampH;

    public void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        MapDef map,
        SimSnapshot snapshot,
        IReadOnlyDictionary<int, Color> playerColors,
        Rectangle dest,
        bool fogEnabled = false,
        int localPlayer = 0,
        IsometricCamera? camera = null,
        int viewportWidth = 0,
        int viewportHeight = 0,
        Rectangle worldView = default,
        bool panUnbound = false) {
        var space = MinimapSpace.From(dest, map.Width, map.Height, panUnbound);
        spriteBatch.Draw(pixel, dest, new Color(8, 12, 18));
        FillRect(spriteBatch, pixel, space, (space.MapMin, space.MapMax), new Color(58, 96, 42));
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                var visible = !fogEnabled || snapshot.IsFogVisible(localPlayer, x, y, map.Width);
                var t = map.TileAt(x, y);
                if (visible && t is 'G') {
                    continue;
                }

                var color = !visible ? Color.Black : t switch {
                    'W' => new Color(36, 90, 130),
                    'T' => new Color(20, 70, 30),
                    'D' => new Color(120, 92, 56),
                    _ => new Color(58, 96, 42)
                };
                var pos = space.ToMinimap(IsometricCamera.TileCenterScreen(x, y));
                if (!InFitted(space, pos)) {
                    continue;
                }
                DrawDot(spriteBatch, pixel, pos, 2, color);
            }
        }

        foreach (var ore in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, ore.TileX, ore.TileY, map.Width)) {
                continue;
            }

            var color = ore.Kind == "oil" ? new Color(48, 36, 28) : new Color(212, 168, 64);
            var pos = space.ToMinimap(IsometricCamera.TileCenterScreen(ore.TileX, ore.TileY));
            if (!InFitted(space, pos)) {
                continue;
            }

            DrawDot(spriteBatch, pixel, pos, 3, color);
        }

        EnsureStamp(dest.Width, dest.Height);
        Array.Clear(_stamp, 0, _stampW * _stampH);
        foreach (var unit in snapshot.Units) {
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, WorldCoords.FixedToTile(unit.X), WorldCoords.FixedToTile(unit.Y), map.Width)) {
                continue;
            }

            var pos = space.ToMinimap(IsometricCamera.WorldToScreen(unit.X, unit.Y));
            if (!InFitted(space, pos)) {
                continue;
            }

            var px = (int)pos.X - dest.X;
            var py = (int)pos.Y - dest.Y;
            if ((uint)px >= (uint)_stampW || (uint)py >= (uint)_stampH) {
                continue;
            }

            var si = py * _stampW + px;
            if (_stamp[si]) {
                continue;
            }

            _stamp[si] = true;
            DrawDot(spriteBatch, pixel, pos, 3, playerColors.GetValueOrDefault(unit.PlayerId, Color.White));
        }

        foreach (var b in snapshot.Buildings) {
            if (fogEnabled && b.PlayerId != localPlayer
                && !BuildingFootprint.AnyTile(
                    b.TileX, b.TileY, b.FootprintW, b.FootprintH,
                    (x, y) => snapshot.IsFogVisible(localPlayer, x, y, map.Width))) {
                continue;
            }

            var pos = space.ToMinimap(IsometricCamera.WorldToScreen(
                BuildingFootprint.WorldX(b.TileX, b.FootprintW),
                BuildingFootprint.WorldY(b.TileY, b.FootprintH)));
            if (!InFitted(space, pos)) {
                continue;
            }

            var size = Math.Max(2, Math.Max(b.FootprintW, b.FootprintH) + 1);
            DrawDot(spriteBatch, pixel, pos, size, playerColors.GetValueOrDefault(b.PlayerId, Color.White));
        }

        if (panUnbound) {
            DrawBounds(spriteBatch, pixel, space, IsometricCamera.MapScreenBounds(map.Width, map.Height), new Color(220, 36, 36), 2);
            DrawBounds(spriteBatch, pixel, space, IsometricCamera.ScrollScreenBounds(map.Width, map.Height), new Color(40, 120, 255), 1);
        }

        if (camera is not null && viewportWidth > 0 && viewportHeight > 0 && worldView.Width > 0 && worldView.Height > 0) {
            var (min, max) = camera.VisibleMapScreenRect(
                worldView.X, worldView.Y, worldView.Width, worldView.Height, viewportWidth, viewportHeight);
            var rect = BoundsToRect(space, (min, max), space.Fitted);
            if (rect.Width > 0 && rect.Height > 0) {
                var fill = new Color(168, 255, 96, 40);
                var frame = new Color(168, 255, 96);
                spriteBatch.Draw(pixel, rect, fill);
                DrawRectFrame(spriteBatch, pixel, rect, frame, 2);
            }
        }
    }

    /// <summary>Maps tile-space points onto the minimap via the rectangular tile lattice.</summary>
    public static Vector2[] TileQuadOnMinimap(Rectangle dest, int mapWidth, int mapHeight, Vector2[] tiles) {
        var quad = new Vector2[tiles.Length];
        if (dest.Width <= 0 || dest.Height <= 0 || mapWidth <= 0 || mapHeight <= 0) {
            return quad;
        }

        var space = MinimapSpace.From(dest, mapWidth, mapHeight);
        for (var i = 0; i < tiles.Length; i++) {
            quad[i] = space.ToMinimap(IsometricCamera.TileSpaceToScreen(tiles[i].X, tiles[i].Y));
        }

        return quad;
    }

    private static void FillRect(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        MinimapSpace space,
        (Vector2 Min, Vector2 Max) bounds,
        Color color) {
        var rect = BoundsToRect(space, bounds, space.Dest);
        if (rect.Width > 0 && rect.Height > 0) {
            spriteBatch.Draw(pixel, rect, color);
        }
    }

    private static void DrawBounds(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        MinimapSpace space,
        (Vector2 Min, Vector2 Max) bounds,
        Color color,
        int thickness) {
        DrawRectFrame(spriteBatch, pixel, BoundsToRect(space, bounds, space.Fitted), color, thickness);
    }

    private static Rectangle BoundsToRect(
        MinimapSpace space,
        (Vector2 Min, Vector2 Max) bounds,
        Rectangle clip) {
        var a = space.ToMinimap(bounds.Min);
        var b = space.ToMinimap(bounds.Max);
        var x0 = (int)MathF.Round(MathF.Min(a.X, b.X));
        var y0 = (int)MathF.Round(MathF.Min(a.Y, b.Y));
        var x1 = (int)MathF.Round(MathF.Max(a.X, b.X));
        var y1 = (int)MathF.Round(MathF.Max(a.Y, b.Y));
        return Rectangle.Intersect(clip, new Rectangle(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)));
    }

    private static void DrawRectFrame(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, Color color, int thickness) {
        if (rect.Width <= 0 || rect.Height <= 0) {
            return;
        }

        var t = Math.Max(1, thickness);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, t), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - t, rect.Width, t), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, t, rect.Height), color);
        spriteBatch.Draw(pixel, new Rectangle(rect.Right - t, rect.Y, t, rect.Height), color);
    }

    private void EnsureStamp(int width, int height) {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        var n = width * height;
        if (_stamp.Length < n) {
            _stamp = new bool[n];
        }

        _stampW = width;
        _stampH = height;
    }

    private static bool InFitted(MinimapSpace space, Vector2 pos) {
        return space.Fitted.Contains((int)MathF.Round(pos.X), (int)MathF.Round(pos.Y));
    }

    private static void DrawDot(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, int size, Color color) {
        var s = Math.Max(1, size);
        spriteBatch.Draw(pixel, new Rectangle((int)MathF.Round(pos.X) - s / 2, (int)MathF.Round(pos.Y) - s / 2, s, s), color);
    }
}
