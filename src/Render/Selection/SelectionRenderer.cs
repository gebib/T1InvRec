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
 * Minimap: dimetric diamond thumbnail + camera frame with the same aspect as the game window.
 */

/// <summary>Draws a 2:1 dimetric minimap into a screen rectangle.</summary>
public sealed class MinimapRenderer {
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
        Rectangle worldView = default) {
        var space = MinimapSpace.From(dest, map.Width, map.Height);
        spriteBatch.Draw(pixel, dest, new Color(8, 12, 18));
        FillDiamond(spriteBatch, pixel, space, IsometricCamera.MapLandDiamond(map.Width, map.Height), new Color(58, 96, 42));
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
                DrawDot(spriteBatch, pixel, space.ToMinimap(IsometricCamera.TileCenterScreen(x, y)), 2, color);
            }
        }

        foreach (var ore in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, ore.TileX, ore.TileY, map.Width)) {
                continue;
            }

            var color = ore.Kind == "oil" ? new Color(48, 36, 28) : new Color(212, 168, 64);
            DrawDot(spriteBatch, pixel, space.ToMinimap(IsometricCamera.TileCenterScreen(ore.TileX, ore.TileY)), 3, color);
        }

        foreach (var unit in snapshot.Units) {
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, WorldCoords.FixedToTile(unit.X), WorldCoords.FixedToTile(unit.Y), map.Width)) {
                continue;
            }

            var pos = space.ToMinimap(IsometricCamera.WorldToScreen(unit.X, unit.Y));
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
            var size = Math.Max(2, Math.Max(b.FootprintW, b.FootprintH) + 1);
            DrawDot(spriteBatch, pixel, pos, size, playerColors.GetValueOrDefault(b.PlayerId, Color.White));
        }

        if (camera is not null && viewportWidth > 0 && viewportHeight > 0 && worldView.Width > 0 && worldView.Height > 0) {
            var (min, max) = camera.VisibleMapScreenRect(
                worldView.X, worldView.Y, worldView.Width, worldView.Height, viewportWidth, viewportHeight);
            var a = space.ToMinimap(min);
            var b = space.ToMinimap(max);
            var x0 = (int)MathF.Floor(MathF.Min(a.X, b.X));
            var y0 = (int)MathF.Floor(MathF.Min(a.Y, b.Y));
            var x1 = (int)MathF.Ceiling(MathF.Max(a.X, b.X));
            var y1 = (int)MathF.Ceiling(MathF.Max(a.Y, b.Y));
            var rect = Rectangle.Intersect(dest, new Rectangle(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)));
            if (rect.Width > 0 && rect.Height > 0) {
                var fill = new Color(168, 255, 96, 40);
                var frame = new Color(168, 255, 96);
                spriteBatch.Draw(pixel, rect, fill);
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), frame);
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), frame);
                spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), frame);
                spriteBatch.Draw(pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), frame);
            }
        }
    }

    /// <summary>Maps tile-space points onto the minimap via 2:1 dimetric projection.</summary>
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

    private static void FillDiamond(SpriteBatch spriteBatch, Texture2D pixel, MinimapSpace space, Vector2[] mapPts, Color color) {
        if (mapPts.Length < 4) {
            return;
        }

        var n = space.ToMinimap(mapPts[0]);
        var e = space.ToMinimap(mapPts[1]);
        var s = space.ToMinimap(mapPts[2]);
        var w = space.ToMinimap(mapPts[3]);
        var top = (int)MathF.Floor(n.Y);
        var bottom = (int)MathF.Ceiling(s.Y);
        for (var y = top; y <= bottom; y++) {
            var t = (y - n.Y) / Math.Max(1f, s.Y - n.Y);
            Vector2 left;
            Vector2 right;
            if (t < 0.5f) {
                var u = t * 2f;
                left = Vector2.Lerp(n, w, u);
                right = Vector2.Lerp(n, e, u);
            } else {
                var u = (t - 0.5f) * 2f;
                left = Vector2.Lerp(w, s, u);
                right = Vector2.Lerp(e, s, u);
            }

            var x0 = (int)MathF.Floor(MathF.Min(left.X, right.X));
            var x1 = (int)MathF.Ceiling(MathF.Max(left.X, right.X));
            if (x1 > x0) {
                spriteBatch.Draw(pixel, new Rectangle(x0, y, x1 - x0, 1), color);
            }
        }
    }

    private static void DrawDot(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, int size, Color color) {
        var s = Math.Max(1, size);
        spriteBatch.Draw(pixel, new Rectangle((int)MathF.Round(pos.X) - s / 2, (int)MathF.Round(pos.Y) - s / 2, s, s), color);
    }
}
