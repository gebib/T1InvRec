using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Effects;
using T1InvRec.Render.Instancing;
using T1InvRec.Render.Shaders;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Sprites;

/*
 * File: src/Render/Sprites/SpriteBatchRenderer.cs
 *
 * Y-sorted unit/building sprites. Player-owned bodies go through <see cref="TeamColorPass"/>
 * (magenta uniform → slot color). Overlays (HP, selection, muzzle) use the default batch.
 */

/// <summary>Draws units and buildings from SimSnapshot.</summary>
public sealed class SpriteBatchRenderer {
    private readonly List<(float sort, Action draw)> _entities = new(256);
    private readonly List<(float sort, Action draw)> _overlays = new(256);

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
        int hoveredId = -1,
        TeamColorPass? teamColor = null,
        bool drawUnitBodies = true) {
        teamColor ??= new TeamColorPass();
        var entities = _entities;
        var overlays = _overlays;
        entities.Clear();
        overlays.Clear();
        var lod = UnitSpriteSheets.LodDirs(camera.Zoom, snapshot.Units.Count);
        ViewCull.UnitPad(camera.ViewScale, out var unitPadX, out var unitPadY);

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
            pos += TempestFieldFx.Shake(
                snapshot,
                BuildingFootprint.WorldX(building.TileX, building.FootprintW),
                BuildingFootprint.WorldY(building.TileY, building.FootprintH),
                building.Id.Value,
                camera.ViewScale);
            var team = playerColors.GetValueOrDefault(building.PlayerId, Color.White);
            var constructing = building.BuildRemaining > 0;
            var hpPct = building.Hp / (float)Math.Max(1, building.MaxHp);
            var body = teamColor.Paint(team, constructing ? (byte)168 : (byte)255);
            if (hpPct < 1f) {
                var wound = Color.Lerp(new Color(200, 36, 20), Color.White, hpPct);
                body = new Color(
                    (byte)(body.R * wound.R / 255),
                    (byte)(body.G * wound.G / 255),
                    (byte)(body.B * wound.B / 255),
                    body.A);
            }
            entities.Add((pos.Y, () => {
                DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.ViewScale, TeamColorPass.Shadow());
                DrawSprite(spriteBatch, tex, pos, camera.ViewScale, body);
            }));
            var showBar = hpPct < 0.999f || ShowHealthBar(building.PlayerId, building.Id.Value, friendlyPlayers, selected, hoveredId);
            overlays.Add((pos.Y, () => {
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

            var hp = unit.Hp / (float)Math.Max(1, unit.MaxHp);
            var massSelect = selected.Count > 64;
            var showBar = hp < 0.999f
                || hoveredId == unit.Id.Value
                || (!massSelect && ShowHealthBar(unit.PlayerId, unit.Id.Value, friendlyPlayers, selected, hoveredId));
            if (!drawUnitBodies && !showBar && !unit.Firing) {
                continue;
            }

            var pos = camera.WorldToView(unit.X, unit.Y, vw, vh);
            pos += TempestFieldFx.Shake(snapshot, unit.X, unit.Y, unit.Id.Value, camera.ViewScale);
            if (!ViewCull.OnScreen(pos, unitPadX, unitPadY, vw, vh)) {
                continue;
            }

            if (!drawUnitBodies) {
                if (showBar) {
                    overlays.Add((pos.Y, () => {
                        DrawBar(spriteBatch, pixel, pos, camera.ViewScale, hp, UnitSpriteSheets.CellWidth, UnitSpriteSheets.CellHeight, overHead: true);
                    }));
                }

                if (unit.Firing) {
                    AddMuzzle(overlays, spriteBatch, data, textures, unit, pos, camera.ViewScale);
                }

                continue;
            }

            var def = data.Unit(unit.DefId);
            var stem = SpriteStem(def.Sprite);
            var anim = unit.Wrecking ? "idle" : unit.Firing ? "attack" : unit.Moving ? "walk" : "idle";
            var frameCount = unit.Wrecking || (!unit.Firing && !unit.Moving) ? UnitSpriteSheets.IdleFrames
                : unit.Firing ? UnitSpriteSheets.AttackFrames
                : UnitSpriteSheets.WalkFrames;
            var frame = unit.Firing
                ? snapshot.Tick % UnitSpriteSheets.AttackFrames
                : unit.Moving
                    ? (snapshot.Tick / 2 + unit.Id.Value) % UnitSpriteSheets.WalkFrames
                    : (snapshot.Tick / 8 + unit.Id.Value) % UnitSpriteSheets.IdleFrames;
            var team = playerColors.GetValueOrDefault(unit.PlayerId, Color.White);
            var color = teamColor.Paint(team);
            if (unit.Wrecking) {
                color = Color.Lerp(color, new Color(255, 80, 16), 0.65f);
            }

            if (textures.TryGetValue(WorldSprite.SheetKey32(stem, anim), out var sheet)) {
                var cell = UnitSpriteSheets.Cell(unit.Facing, frame, lod, frameCount);
                entities.Add((pos.Y, () => {
                    DrawCell(spriteBatch, sheet, cell, pos + shadowOffset, camera.ViewScale, TeamColorPass.Shadow(90));
                    DrawCell(spriteBatch, sheet, cell, pos, camera.ViewScale, color);
                }));
                if (showBar) {
                    overlays.Add((pos.Y, () => {
                        DrawBar(spriteBatch, pixel, pos, camera.ViewScale, hp, UnitSpriteSheets.CellWidth, UnitSpriteSheets.CellHeight, overHead: true);
                    }));
                }
            } else {
                var legacyFrame = unit.Moving ? (snapshot.Tick / 3 + unit.Id.Value) % 4 : 0;
                if (!textures.TryGetValue(stem + "_" + legacyFrame, out var tex) && !textures.TryGetValue(def.Sprite, out tex)) {
                    continue;
                }

                var flip = unit.Facing is >= 12 and <= 20 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                entities.Add((pos.Y, () => {
                    DrawSprite(spriteBatch, tex, pos + shadowOffset, camera.ViewScale, TeamColorPass.Shadow(90), flip);
                    DrawSprite(spriteBatch, tex, pos, camera.ViewScale, color, flip);
                }));
                if (showBar) {
                    overlays.Add((pos.Y, () => {
                        DrawBar(spriteBatch, pixel, pos, camera.ViewScale, hp, tex.Width, tex.Height, overHead: true);
                    }));
                }
            }

            if (unit.Firing) {
                AddMuzzle(overlays, spriteBatch, data, textures, unit, pos, camera.ViewScale, def);
            }
        }

        entities.Sort((a, b) => a.sort.CompareTo(b.sort));
        overlays.Sort((a, b) => a.sort.CompareTo(b.sort));
        teamColor.BeginOwned(spriteBatch, ambient);
        foreach (var item in entities) {
            item.draw();
        }

        spriteBatch.End();
        DrawBatch.Begin(spriteBatch);
        foreach (var item in overlays) {
            item.draw();
        }

        spriteBatch.End();
    }

    private static void AddMuzzle(
        List<(float sort, Action draw)> overlays,
        SpriteBatch spriteBatch,
        DefinitionRegistry data,
        IReadOnlyDictionary<string, Texture2D> textures,
        SnapshotUnit unit,
        Vector2 pos,
        float zoom,
        UnitDef? def = null) {
        def ??= data.TryGetUnit(unit.DefId, out var found) ? found : null;
        if (def is null) {
            return;
        }

        var muzzleKey = MuzzleKey(data.Weapon(def.WeaponId)?.ProjectileFamily);
        if (!textures.TryGetValue(muzzleKey, out var muzzle)) {
            return;
        }

        var flash = MuzzleScreen(pos, unit.Facing, zoom, def.Category);
        overlays.Add((pos.Y + 0.4f, () => {
            DrawSprite(spriteBatch, muzzle, flash, zoom, Color.White);
        }));
    }

    private static string SpriteStem(string sprite) {
        var stem = sprite.Replace('\\', '/');
        if (stem.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) {
            stem = stem[..^4];
        }

        return stem;
    }

    private static string MuzzleKey(string? family) {
        return family switch {
            "cannon" => "fx_muzzle_cannon",
            "beam" => "fx_muzzle_beam",
            "missile" => "fx_muzzle_missile",
            _ => "fx_muzzle_smallarms"
        };
    }

    private static Vector2 MuzzleScreen(Vector2 unitPos, int facing, float zoom, string category) {
        var yaw = facing / (float)UnitSpriteSheets.Dirs * MathF.PI * 2f;
        var reach = category is "infantry" or "hero" ? 22f : 34f;
        return unitPos + new Vector2(MathF.Cos(yaw), MathF.Sin(yaw) * 0.5f) * reach * zoom;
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

    private static void DrawCell(SpriteBatch spriteBatch, Texture2D tex, Rectangle source, Vector2 pos, float zoom, Color color) {
        var origin = WorldSprite.CellOrigin(source.Width, source.Height);
        spriteBatch.Draw(tex, pos, source, color, 0f, origin, zoom, SpriteEffects.None, 0f);
    }

    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color, SpriteEffects flip = SpriteEffects.None) {
        var origin = WorldSprite.FootOrigin(tex.Width, tex.Height);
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
