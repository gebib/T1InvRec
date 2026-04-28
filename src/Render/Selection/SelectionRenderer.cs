using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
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
        int localPlayer = 0) {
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
                && !snapshot.IsFogVisible(localPlayer, b.TileX, b.TileY, map.Width)) {
                continue;
            }
            spriteBatch.Draw(pixel, new Rectangle(
                dest.X + (int)(b.TileX * cw), dest.Y + (int)(b.TileY * ch), 4, 4), playerColors.GetValueOrDefault(b.PlayerId, Color.White));
        }
    }
}
