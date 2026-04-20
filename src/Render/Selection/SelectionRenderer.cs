using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Selection;

/*
 * File: src/Render/Selection/SelectionRenderer.cs
 *
 * Minimap: terrain + units + camera frustum cue in a HUD rectangle.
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
        spriteBatch.Draw(pixel, dest, new Color(12, 16, 22, 220));
        var cw = dest.Width / (float)map.Width;
        var ch = dest.Height / (float)map.Height;
        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                var visible = !fogEnabled || snapshot.IsFogVisible(localPlayer, x, y, map.Width);
                var t = map.TileAt(x, y);
                var color = !visible ? Color.Black : t switch {
                    'W' => new Color(30, 70, 120),
                    'T' => new Color(20, 70, 30),
                    _ => new Color(50, 90, 40)
                };
                spriteBatch.Draw(pixel, new Rectangle(
                    dest.X + (int)(x * cw), dest.Y + (int)(y * ch),
                    Math.Max(1, (int)cw), Math.Max(1, (int)ch)), color);
            }
        }

        foreach (var ore in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, ore.TileX, ore.TileY, map.Width)) {
                continue;
            }
            spriteBatch.Draw(pixel, new Rectangle(
                dest.X + (int)(ore.TileX * cw), dest.Y + (int)(ore.TileY * ch), 3, 3), Color.Cyan);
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
