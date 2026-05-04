using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Gameplay;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Selection;

/*
 * File: src/Render/Selection/SelectionRenderer.cs
 *
 * Minimap: terrain bodies + units in a HUD rectangle (no tile grid).
 */

/// <summary>Draws a top-down minimap into a screen rectangle.</summary>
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
        spriteBatch.Draw(pixel, dest, new Color(58, 96, 42));
        var cw = dest.Width / (float)map.Width;
        var ch = dest.Height / (float)map.Height;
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
                var x0 = dest.X + (int)MathF.Floor(x * cw);
                var y0 = dest.Y + (int)MathF.Floor(y * ch);
                var x1 = dest.X + (int)MathF.Ceiling((x + 1) * cw);
                var y1 = dest.Y + (int)MathF.Ceiling((y + 1) * ch);
                spriteBatch.Draw(pixel, new Rectangle(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)), color);
            }
        }

        foreach (var ore in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, ore.TileX, ore.TileY, map.Width)) {
                continue;
            }
            spriteBatch.Draw(pixel, new Rectangle(
                dest.X + (int)(ore.TileX * cw), dest.Y + (int)(ore.TileY * ch), 3, 3),
                ore.Kind == "oil" ? new Color(48, 36, 28) : new Color(212, 168, 64));
        }

        foreach (var unit in snapshot.Units) {
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, unit.X / 1024, unit.Y / 1024, map.Width)) {
                continue;
            }
            var tx = unit.X / 1024f;
            var ty = unit.Y / 1024f;
            spriteBatch.Draw(pixel, new Rectangle(
                dest.X + (int)(tx * cw), dest.Y + (int)(ty * ch), 3, 3), playerColors.GetValueOrDefault(unit.PlayerId, Color.White));
        }

        foreach (var b in snapshot.Buildings) {
            if (fogEnabled && b.PlayerId != localPlayer
                && !BuildingFootprint.AnyTile(
                    b.TileX, b.TileY, b.FootprintW, b.FootprintH,
                    (x, y) => snapshot.IsFogVisible(localPlayer, x, y, map.Width))) {
                continue;
            }
            var bw = Math.Max(2, (int)MathF.Ceiling(b.FootprintW * cw));
            var bh = Math.Max(2, (int)MathF.Ceiling(b.FootprintH * ch));
            spriteBatch.Draw(pixel, new Rectangle(
                dest.X + (int)(b.TileX * cw), dest.Y + (int)(b.TileY * ch), bw, bh),
                playerColors.GetValueOrDefault(b.PlayerId, Color.White));
        }

        if (camera is not null && viewportWidth > 0 && viewportHeight > 0 && worldView.Width > 0 && worldView.Height > 0) {
            var tiles = camera.VisibleTileQuad(
                worldView.X, worldView.Y, worldView.Width, worldView.Height, viewportWidth, viewportHeight);
            var quad = TileQuadOnMinimap(dest, map.Width, map.Height, tiles);
            var frame = new Color(168, 255, 96);
            FillParallelogram(spriteBatch, pixel, quad, dest, new Color(168, 255, 96, 40));
            for (var i = 0; i < 4; i++) {
                DrawClippedLine(spriteBatch, pixel, quad[i], quad[(i + 1) % 4], dest, frame, 2f);
            }
        }
    }

    /// <summary>Maps tile-space points onto the minimap destination rectangle.</summary>
    public static Vector2[] TileQuadOnMinimap(Rectangle dest, int mapWidth, int mapHeight, Vector2[] tiles) {
        var quad = new Vector2[tiles.Length];
        if (dest.Width <= 0 || dest.Height <= 0 || mapWidth <= 0 || mapHeight <= 0) {
            return quad;
        }

        var cw = dest.Width / (float)mapWidth;
        var ch = dest.Height / (float)mapHeight;
        for (var i = 0; i < tiles.Length; i++) {
            quad[i] = new Vector2(dest.X + tiles[i].X * cw, dest.Y + tiles[i].Y * ch);
        }

        return quad;
    }

    private static void FillParallelogram(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Vector2[] quad,
        Rectangle dest,
        Color color) {
        if (quad.Length < 4) {
            return;
        }

        var minY = quad[0].Y;
        var maxY = quad[0].Y;
        for (var i = 1; i < 4; i++) {
            minY = MathF.Min(minY, quad[i].Y);
            maxY = MathF.Max(maxY, quad[i].Y);
        }

        var y0 = Math.Max(dest.Y, (int)MathF.Floor(minY));
        var y1 = Math.Min(dest.Bottom - 1, (int)MathF.Ceiling(maxY));
        for (var y = y0; y <= y1; y++) {
            var scan = y + 0.5f;
            var xMin = float.PositiveInfinity;
            var xMax = float.NegativeInfinity;
            for (var i = 0; i < 4; i++) {
                var a = quad[i];
                var b = quad[(i + 1) % 4];
                if (a.Y > b.Y) {
                    (a, b) = (b, a);
                }

                if (scan < a.Y || scan >= b.Y || b.Y - a.Y < 0.001f) {
                    continue;
                }

                var x = a.X + (scan - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                xMin = MathF.Min(xMin, x);
                xMax = MathF.Max(xMax, x);
            }

            if (xMax <= xMin) {
                continue;
            }

            var x0 = Math.Max(dest.X, (int)MathF.Floor(xMin));
            var x1 = Math.Min(dest.Right, (int)MathF.Ceiling(xMax));
            if (x1 > x0) {
                spriteBatch.Draw(pixel, new Rectangle(x0, y, x1 - x0, 1), color);
            }
        }
    }

    private static void DrawClippedLine(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Vector2 a,
        Vector2 b,
        Rectangle dest,
        Color color,
        float thickness) {
        if (!ClipToRect(ref a, ref b, dest)) {
            return;
        }

        var d = b - a;
        var len = d.Length();
        if (len < 1f) {
            return;
        }

        spriteBatch.Draw(
            pixel, a, null, color, MathF.Atan2(d.Y, d.X), Vector2.Zero,
            new Vector2(len, Math.Max(1f, thickness)), SpriteEffects.None, 0f);
    }

    private static bool ClipToRect(ref Vector2 a, ref Vector2 b, Rectangle r) {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var t0 = 0f;
        var t1 = 1f;
        if (!ClipT(-dx, a.X - r.X, ref t0, ref t1)
            || !ClipT(dx, r.Right - a.X, ref t0, ref t1)
            || !ClipT(-dy, a.Y - r.Y, ref t0, ref t1)
            || !ClipT(dy, r.Bottom - a.Y, ref t0, ref t1)) {
            return false;
        }

        if (t1 < 1f) {
            b = a + new Vector2(dx, dy) * t1;
        }

        if (t0 > 0f) {
            a += new Vector2(dx, dy) * t0;
        }

        return true;
    }

    private static bool ClipT(float p, float q, ref float t0, ref float t1) {
        if (MathF.Abs(p) < 1e-5f) {
            return q >= 0f;
        }

        var t = q / p;
        if (p < 0f) {
            if (t > t1) {
                return false;
            }

            if (t > t0) {
                t0 = t;
            }
        } else {
            if (t < t0) {
                return false;
            }

            if (t < t1) {
                t1 = t;
            }
        }

        return true;
    }
}
