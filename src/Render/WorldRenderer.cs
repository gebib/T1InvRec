using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Effects;
using T1InvRec.Render.FogOfWar;
using T1InvRec.Render.Instancing;
using T1InvRec.Render.Selection;
using T1InvRec.Render.Shaders;
using T1InvRec.Render.Sprites;
using T1InvRec.Render.Terrain;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render;

/*
 * File: src/Render/WorldRenderer.cs
 *
 * Orchestrates terrain + GPU-instanced unit bodies + SpriteBatch overlays.
 * Map boundary = C&C-style screen rectangles (red outer tile AABB, blue inner
 * playable / camera limit). Render never writes Sim; formation ghosts are painted
 * by MatchPlay via afterGround.
 */

/// <summary>World draw entry used by Game1 during skirmish.</summary>
public sealed class WorldRenderer : IDisposable {
    private readonly TerrainRenderer _terrain = new();
    private readonly SpriteBatchRenderer _sprites = new();
    private readonly FogOfWarRenderer _fog = new();
    private InstancedSpriteRenderer? _instancedSprites;
    public VfxRenderer Vfx { get; } = new();
    public SuperweaponFxRenderer Superweapons { get; } = new();
    public MinimapRenderer Minimap { get; } = new();
    public DayNightCycle DayNight { get; } = new();
    public TeamColorPass TeamColor { get; } = new();

    /// <summary>Binds the atlas instancing effect. Null effect keeps SpriteBatch unit bodies.</summary>
    public void BindInstancedSprites(GraphicsDevice device, Effect? effect) {
        _instancedSprites?.Dispose();
        _instancedSprites = new InstancedSpriteRenderer(device, effect);
    }

    public void Draw(
        GraphicsDevice device,
        SpriteBatch spriteBatch,
        MapDef map,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<string, Texture2D> textures,
        Texture2D pixel,
        IReadOnlyDictionary<int, Color> playerColors,
        IReadOnlySet<int> selected,
        IReadOnlySet<int> friendlyPlayers,
        int worldVw,
        int worldVh,
        bool fogEnabled = false,
        int localPlayer = 0,
        bool tileGrid = false,
        int hoveredId = -1,
        bool showMapBounds = false,
        bool collisionBoxes = false,
        Action<SpriteBatch>? afterGround = null) {
        device.Clear(Color.Lerp(new Color(4, 6, 14), DayNightCycle.Albedo(DayNight.Ambient), 0.5f));
        DrawBatch.Begin(spriteBatch);
        _terrain.Draw(spriteBatch, map, snapshot, camera, textures, pixel, worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer);
        _fog.Draw(spriteBatch, pixel, map, snapshot, camera, worldVw, worldVh, fogEnabled, localPlayer);
        afterGround?.Invoke(spriteBatch);
        _terrain.DrawProps(spriteBatch, map, snapshot, camera, textures, worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer);
        spriteBatch.End();
        var gpuUnits = false;
        if (_instancedSprites is { CanDraw: true }) {
            using (RtsProfiler.Scope("InstancedSprites")) {
                gpuUnits = InstancedSpriteScene.SubmitUnits(
                    _instancedSprites,
                    device,
                    data,
                    snapshot,
                    camera,
                    textures,
                    playerColors,
                    worldVw,
                    worldVh,
                    DayNight.Ambient,
                    DayNight.ShadowOffset,
                    fogEnabled,
                    localPlayer,
                    TeamColor);
            }
        }

        _sprites.Draw(
            spriteBatch, data, snapshot, camera, textures, pixel, playerColors, selected, friendlyPlayers,
            worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer, hoveredId, TeamColor,
            drawUnitBodies: !gpuUnits);
        DrawBatch.Begin(spriteBatch);
        Vfx.Draw(spriteBatch, pixel, camera, worldVw, worldVh);
        Superweapons.Draw(spriteBatch, pixel, data, snapshot, camera, playerColors, worldVw, worldVh, snapshot.Tick * 0.1f);
        DrawContainers(spriteBatch, pixel, snapshot, camera, worldVw, worldVh, fogEnabled, localPlayer);
        if (showMapBounds) {
            DrawMapRectBounds(spriteBatch, pixel, map, camera, worldVw, worldVh);
        }
        if (tileGrid) {
            _terrain.DrawTileGrid(spriteBatch, pixel, map, camera, worldVw, worldVh);
        }

        if (collisionBoxes) {
            DrawCollisionBoxes(spriteBatch, pixel, data, snapshot, camera, worldVw, worldVh, fogEnabled, localPlayer);
        }

        spriteBatch.End();
    }

    private static void DrawMapRectBounds(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        MapDef map,
        IsometricCamera camera,
        int vw,
        int vh) {
        var outer = camera.MapOuterRectView(map.Width, map.Height, vw, vh);
        var inner = camera.MapScrollLimitView(map.Width, map.Height, vw, vh);
        var red = new Color(220, 36, 36);
        var blue = new Color(40, 120, 255);
        DrawClosedPoly(spriteBatch, pixel, outer, red, thickness: 3f);
        DrawClosedPoly(spriteBatch, pixel, inner, blue, thickness: 2f);
    }

    private static void DrawContainers(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        SimSnapshot snapshot,
        IsometricCamera camera,
        int vw,
        int vh,
        bool fogEnabled,
        int localPlayer) {
        foreach (var box in snapshot.Containers) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, box.TileX, box.TileY, snapshot.MapWidth)) {
                continue;
            }

            var pos = camera.WorldToView(
                WorldCoords.TileCenterFixed(box.TileX),
                WorldCoords.TileCenterFixed(box.TileY), vw, vh);
            var claimed = box.OwnerPlayerId >= 0;
            var color = claimed ? new Color(220, 170, 40) : new Color(196, 140, 48);
            var w = Math.Max(8, (int)MathF.Round(14 * camera.ViewScale));
            var h = Math.Max(6, (int)MathF.Round(10 * camera.ViewScale));
            spriteBatch.Draw(pixel, new Rectangle((int)MathF.Round(pos.X - w / 2f), (int)MathF.Round(pos.Y - h / 2f), w, h), color);
            spriteBatch.Draw(pixel, new Rectangle((int)MathF.Round(pos.X - w / 2f), (int)MathF.Round(pos.Y - h / 2f), w, 2), Color.Black);
        }
    }

    private static void DrawCollisionBoxes(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        int vw,
        int vh,
        bool fogEnabled,
        int localPlayer) {
        var unitColor = new Color(255, 214, 64);
        var buildingColor = new Color(48, 210, 255);
        foreach (var unit in snapshot.Units) {
            var ux = WorldCoords.FixedToTile(unit.X);
            var uy = WorldCoords.FixedToTile(unit.Y);
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, ux, uy, snapshot.MapWidth)) {
                continue;
            }

            var radius = data.TryGetUnit(unit.DefId, out var def)
                ? def.CollisionRadiusUnits
                : CollisionBody.InfantryRadius;
            DrawWorldCircle(spriteBatch, pixel, camera, unit.X, unit.Y, radius, vw, vh, unitColor, 1.5f);
        }

        foreach (var building in snapshot.Buildings) {
            if (fogEnabled && building.PlayerId != localPlayer
                && !BuildingFootprint.AnyTile(
                    building.TileX, building.TileY, building.FootprintW, building.FootprintH,
                    (x, y) => snapshot.IsFogVisible(localPlayer, x, y, snapshot.MapWidth))) {
                continue;
            }

            DrawWorldRect(spriteBatch, pixel, camera, building.TileX, building.TileY, building.FootprintW, building.FootprintH, vw, vh, buildingColor, 2f);
        }
    }

    private static void DrawWorldRect(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        IsometricCamera camera,
        int tileX,
        int tileY,
        int tilesW,
        int tilesH,
        int vw,
        int vh,
        Color color,
        float thickness) {
        var corners = BuildingFootprint.WorldCorners(tileX, tileY, tilesW, tilesH);
        var pts = new Vector2[corners.Length];
        for (var i = 0; i < corners.Length; i++) {
            pts[i] = camera.WorldToView(corners[i].X, corners[i].Y, vw, vh);
        }

        DrawClosedPoly(spriteBatch, pixel, pts, color, thickness);
    }

    private static void DrawWorldCircle(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        IsometricCamera camera,
        int worldX,
        int worldY,
        int radius,
        int vw,
        int vh,
        Color color,
        float thickness) {
        const int segments = 12;
        var r = Math.Max(8, radius);
        var pts = new Vector2[segments];
        for (var i = 0; i < segments; i++) {
            var a = i * (MathF.PI * 2f / segments);
            var wx = worldX + (int)MathF.Round(MathF.Cos(a) * r);
            var wy = worldY + (int)MathF.Round(MathF.Sin(a) * r);
            pts[i] = camera.WorldToView(wx, wy, vw, vh);
        }

        DrawClosedPoly(spriteBatch, pixel, pts, color, thickness);
    }

    private static void DrawClosedPoly(SpriteBatch spriteBatch, Texture2D pixel, Vector2[] pts, Color color, float thickness) {
        for (var i = 0; i < pts.Length; i++) {
            var a = pts[i];
            var b = pts[(i + 1) % pts.Length];
            var d = b - a;
            var len = d.Length();
            if (len < 1f) {
                continue;
            }

            var angle = MathF.Atan2(d.Y, d.X);
            spriteBatch.Draw(pixel, a, null, color, angle, Vector2.Zero, new Vector2(len, thickness), SpriteEffects.None, 0f);
        }
    }

    public void Dispose() {
        _instancedSprites?.Dispose();
        _instancedSprites = null;
        TeamColor.Dispose();
    }
}
