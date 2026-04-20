using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Sprites;

/*
 * File: src/Render/Sprites/SpriteBatchRenderer.cs
 *
 * Y-sorted unit/building sprites with faction tint, blob shadows, and HP bars.
 */

/// <summary>Draws units and buildings from SimSnapshot.</summary>
public sealed class SpriteBatchRenderer {
    public void Draw(
        SpriteBatch spriteBatch,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<string, Texture2D> textures,
        Texture2D pixel,
        IReadOnlyDictionary<int, Color> playerColors,
        IReadOnlySet<int> selected,
        int vw,
        int vh,
        Color ambient,
        Vector2 shadowOffset,
        bool fogEnabled = false,
        int localPlayer = 0) {
        var items = new List<(float sort, Action draw)>();

        foreach (var building in snapshot.Buildings) {
            if (fogEnabled && building.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, building.TileX, building.TileY, snapshot.MapWidth)) {
                continue;
            }
            var def = data.Building(building.DefId);
            if (!textures.TryGetValue(def.Sprite, out var tex)) {
                continue;
            }

            var pos = camera.WorldToView(building.TileX * 1024 + 512, building.TileY * 1024 + 512, vw, vh);
            var color = Tint(playerColors.GetValueOrDefault(building.PlayerId, Color.White), ambient);
            var constructing = building.BuildRemaining > 0;
            items.Add((pos.Y, () => {
                DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.Zoom, new Color(0, 0, 0, 80));
                DrawSprite(spriteBatch, tex, pos, camera.Zoom, constructing ? color * 0.6f : color);
                DrawBar(spriteBatch, pixel, pos, camera.Zoom, building.Hp / (float)Math.Max(1, building.MaxHp), tex.Width);
                if (selected.Contains(building.Id.Value)) {
                    DrawSelection(spriteBatch, pixel, pos, camera.Zoom, tex.Width);
                }
            }));
        }

        foreach (var unit in snapshot.Units) {
            var ux = unit.X / 1024;
            var uy = unit.Y / 1024;
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, ux, uy, snapshot.MapWidth)) {
                continue;
            }
            var def = data.Unit(unit.DefId);
            var stem = def.Sprite.Replace('\\', '/');
            if (stem.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
                stem = stem[..^4];
            }

            var frame = unit.Moving ? (snapshot.Tick / 3 + unit.Id.Value) % 4 : 0;
            if (!textures.TryGetValue(stem + "_" + frame, out var tex) && !textures.TryGetValue(def.Sprite, out tex)) {
                continue;
            }

            var pos = camera.WorldToView(unit.X, unit.Y, vw, vh);
            var color = Tint(playerColors.GetValueOrDefault(unit.PlayerId, Color.White), ambient);
            var flip = unit.Facing == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            items.Add((pos.Y, () => {
                DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.Zoom, new Color(0, 0, 0, 90), flip);
                DrawSprite(spriteBatch, tex, pos, camera.Zoom, color, flip);
                DrawBar(spriteBatch, pixel, pos, camera.Zoom, unit.Hp / (float)Math.Max(1, unit.MaxHp), tex.Width);
                if (selected.Contains(unit.Id.Value)) {
                    DrawSelection(spriteBatch, pixel, pos, camera.Zoom, tex.Width);
                }
            }));
        }

        items.Sort((a, b) => a.sort.CompareTo(b.sort));
        foreach (var item in items) {
            item.draw();
        }
    }

    private static Color Tint(Color faction, Color ambient) {
        return new Color(
            (byte)(faction.R * ambient.R / 255),
            (byte)(faction.G * ambient.G / 255),
            (byte)(faction.B * ambient.B / 255),
            (byte)255);
    }

    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color, SpriteEffects flip = SpriteEffects.None) {
        var w = tex.Width * zoom;
        var h = tex.Height * zoom;
        spriteBatch.Draw(tex, new Rectangle((int)(pos.X - w / 2f), (int)(pos.Y - h + 8 * zoom), (int)w, (int)h), null, color, 0f, Vector2.Zero, flip, 0f);
    }

    private static void DrawBar(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, float zoom, float pct, int spriteW) {
        var w = Math.Max(16, spriteW * zoom * 0.6f);
        var x = pos.X - w / 2f;
        var y = pos.Y - 28 * zoom;
        spriteBatch.Draw(pixel, new Rectangle((int)x, (int)y, (int)w, 4), Color.Black);
        spriteBatch.Draw(pixel, new Rectangle((int)x, (int)y, (int)(w * Math.Clamp(pct, 0, 1)), 4),
            pct > 0.5f ? Color.LimeGreen : pct > 0.25f ? Color.Gold : Color.OrangeRed);
    }

    private static void DrawSelection(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, float zoom, int spriteW) {
        var w = (int)(spriteW * zoom * 0.7f);
        var rect = new Rectangle((int)(pos.X - w / 2f), (int)(pos.Y - 6 * zoom), w, (int)(8 * zoom));
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), Color.Lime);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), Color.Lime);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), Color.Lime);
        spriteBatch.Draw(pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), Color.Lime);
    }
}
