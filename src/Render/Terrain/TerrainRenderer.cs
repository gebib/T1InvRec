using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Terrain;

/*
 * File: src/Render/Terrain/TerrainRenderer.cs
 *
 * Draws diamond grass/water tiles and tree/ore overlays from MapDef + snapshot ore.
 */

/// <summary>Isometric terrain tile rendering.</summary>
public sealed class TerrainRenderer {
    public void Draw(
        SpriteBatch spriteBatch,
        MapDef map,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<string, Texture2D> textures,
        Texture2D pixel,
        int vw,
        int vh,
        Color ambient,
        Vector2 shadowOffset,
        bool fogEnabled = false,
        int localPlayer = 0) {
        var grass = textures["grass"];
        var water = textures["water"];
        var tree = textures["tree"];
        var ore = textures["ore"];
        var pad = (int)(IsometricCamera.TileWidth * camera.Zoom) + 48;
        var (x0, y0) = camera.ScreenToTile(-pad, -pad, vw, vh);
        var (x1, y1) = camera.ScreenToTile(vw + pad, -pad, vw, vh);
        var (x2, y2) = camera.ScreenToTile(-pad, vh + pad, vw, vh);
        var (x3, y3) = camera.ScreenToTile(vw + pad, vh + pad, vw, vh);
        var minX = Math.Clamp(Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)) - 1, 0, map.Width);
        var maxX = Math.Clamp(Math.Max(Math.Max(x0, x1), Math.Max(x2, x3)) + 2, 0, map.Width);
        var minY = Math.Clamp(Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)) - 1, 0, map.Height);
        var maxY = Math.Clamp(Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)) + 2, 0, map.Height);
        var step = camera.Zoom < 0.35f ? 2 : 1;

        for (var y = minY; y < maxY; y += step) {
            for (var x = minX; x < maxX; x += step) {
                var visible = !fogEnabled || snapshot.IsFogVisible(localPlayer, x, y, map.Width);
                var tile = map.TileAt(x, y);
                var tex = tile == 'W' ? water : grass;
                var pos = camera.WorldToView(x * 1024 + 512, y * 1024 + 512, vw, vh);
                var dest = new Rectangle(
                    (int)(pos.X - IsometricCamera.TileWidth / 2f * camera.Zoom * step),
                    (int)(pos.Y - IsometricCamera.TileHeight / 2f * camera.Zoom * step),
                    (int)(IsometricCamera.TileWidth * camera.Zoom * step),
                    (int)(IsometricCamera.TileHeight * camera.Zoom * step));
                spriteBatch.Draw(tex, dest, visible ? ambient : Color.Black);

                if (tile == 'T' && visible && step == 1) {
                    DrawSprite(spriteBatch, tree, pos + shadowOffset, camera.Zoom, new Color(0, 0, 0, 90));
                    DrawSprite(spriteBatch, tree, pos, camera.Zoom, ambient);
                }
            }
        }

        foreach (var node in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, node.TileX, node.TileY, map.Width)) {
                continue;
            }
            var pos = camera.WorldToView(node.TileX * 1024 + 512, node.TileY * 1024 + 512, vw, vh);
            DrawSprite(spriteBatch, ore, pos, camera.Zoom, ambient);
        }

        // Rectangular map frame is drawn by WorldRenderer (axis-aligned AABB).
    }

    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color) {
        var w = tex.Width * zoom;
        var h = tex.Height * zoom;
        spriteBatch.Draw(tex, new Rectangle((int)(pos.X - w / 2f), (int)(pos.Y - h + 16 * zoom), (int)w, (int)h), color);
    }
}
