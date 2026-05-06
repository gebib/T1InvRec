using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Shaders;
using T1InvRec.Data.World;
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
        IReadOnlySet<int> friendlyPlayers,
        int vw,
        int vh,
        Color ambient,
        Vector2 shadowOffset,
        bool fogEnabled = false,
        int localPlayer = 0,
        int hoveredId = -1) {
        var items = new List<(float sort, Action draw)>();

        foreach (var building in snapshot.Buildings) {
            if (fogEnabled && building.PlayerId != localPlayer
                && !BuildingFootprint.AnyTile(
                    building.TileX, building.TileY, building.FootprintW, building.FootprintH,
                    (x, y) => snapshot.IsFogVisible(localPlayer, x, y, snapshot.MapWidth))) {
                continue;
            }
            var def = data.Building(building.DefId);
            if (!textures.TryGetValue(def.Sprite, out var tex)) {
                continue;
            }

            var pos = camera.WorldToView(
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH), vw, vh);
            var color = DayNightCycle.EntityTint(playerColors.GetValueOrDefault(building.PlayerId, Color.White), ambient);
            var constructing = building.BuildRemaining > 0;
            items.Add((pos.Y, () => {
                DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.ViewScale, new Color(0, 0, 0, 80));
                DrawSprite(spriteBatch, tex, pos, camera.ViewScale, constructing ? color * 0.6f : color);
                var showBar = ShowHealthBar(building.PlayerId, building.Id.Value, friendlyPlayers, selected, hoveredId);
                if (showBar) {
                    DrawBar(spriteBatch, pixel, pos, camera.ViewScale, building.Hp / (float)Math.Max(1, building.MaxHp), tex.Width);
                }

                if (friendlyPlayers.Contains(building.PlayerId) && selected.Contains(building.Id.Value)) {
                    DrawSelection(spriteBatch, pixel, pos, camera.ViewScale, tex.Width);
                }
            }));
        }

        foreach (var unit in snapshot.Units) {
            var ux = WorldCoords.FixedToTile(unit.X);
            var uy = WorldCoords.FixedToTile(unit.Y);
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
            var color = DayNightCycle.EntityTint(playerColors.GetValueOrDefault(unit.PlayerId, Color.White), ambient);
            var flip = unit.Facing == 2 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            items.Add((pos.Y, () => {
                DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.ViewScale, new Color(0, 0, 0, 90), flip);
                DrawSprite(spriteBatch, tex, pos, camera.ViewScale, color, flip);
                if (ShowHealthBar(unit.PlayerId, unit.Id.Value, friendlyPlayers, selected, hoveredId)) {
                    DrawBar(spriteBatch, pixel, pos, camera.ViewScale, unit.Hp / (float)Math.Max(1, unit.MaxHp), tex.Width, tex.Height, overHead: true);
                }
            }));
        }

        items.Sort((a, b) => a.sort.CompareTo(b.sort));
        foreach (var item in items) {
            item.draw();
        }
    }

    private static bool ShowHealthBar(
        int playerId,
        int entityId,
        IReadOnlySet<int> friendlyPlayers,
        IReadOnlySet<int> selected,
        int hoveredId) {
        if (friendlyPlayers.Contains(playerId) && selected.Contains(entityId)) {
            return true;
        }

        return hoveredId == entityId;
    }

    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color, SpriteEffects flip = SpriteEffects.None) {
        var origin = new Vector2(tex.Width * 0.5f, tex.Height - 8f);
        spriteBatch.Draw(tex, pos, null, color, 0f, origin, zoom, flip, 0f);
    }

    private static void DrawBar(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, float zoom, float pct, int spriteW, int spriteH = 0, bool overHead = false) {
        var w = Math.Max(12, spriteW * zoom * (overHead ? 0.45f : 0.6f));
        var thickness = overHead ? 3 : 4;
        var x = (int)MathF.Round(pos.X - w / 2f);
        var y = overHead
            ? (int)MathF.Round(pos.Y - (Math.Max(spriteH, 16) - 2f) * zoom)
            : (int)MathF.Round(pos.Y - 28 * zoom);
        spriteBatch.Draw(pixel, new Rectangle(x, y, (int)MathF.Round(w), thickness), Color.Black);
        spriteBatch.Draw(pixel, new Rectangle(x, y, (int)MathF.Round(w * Math.Clamp(pct, 0, 1)), thickness),
            pct > 0.5f ? Color.LimeGreen : pct > 0.25f ? Color.Gold : Color.OrangeRed);
    }

    private static void DrawSelection(SpriteBatch spriteBatch, Texture2D pixel, Vector2 pos, float zoom, int spriteW) {
        var teal = new Color(32, 230, 210);
        var w = Math.Max(1, (int)MathF.Round(spriteW * zoom * 0.85f));
        var h = Math.Max(6, (int)MathF.Round(10 * zoom));
        var rect = new Rectangle((int)MathF.Round(pos.X - w / 2f), (int)MathF.Round(pos.Y - 4 * zoom), w, h);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, 2), teal);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - 2, rect.Width, 2), teal);
        spriteBatch.Draw(pixel, new Rectangle(rect.X, rect.Y, 2, rect.Height), teal);
        spriteBatch.Draw(pixel, new Rectangle(rect.Right - 2, rect.Y, 2, rect.Height), teal);
    }
}
