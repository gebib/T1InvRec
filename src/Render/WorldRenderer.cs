using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Selection;
using T1InvRec.Render.FogOfWar;
using T1InvRec.Render.Shaders;
using T1InvRec.Render.Sprites;
using T1InvRec.Render.Terrain;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render;

/*
 * File: src/Render/WorldRenderer.cs
 *
 * Orchestrates terrain + entity draw. Map boundary = dimetric diamonds (red outer, blue playable).
 */

/// <summary>World draw entry used by Game1 during skirmish.</summary>
public sealed class WorldRenderer {
    private readonly TerrainRenderer _terrain = new();
    private readonly SpriteBatchRenderer _sprites = new();
    private readonly FogOfWarRenderer _fog = new();
    public MinimapRenderer Minimap { get; } = new();
    public DayNightCycle DayNight { get; } = new();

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
        int hoveredId = -1) {
        device.Clear(Color.Lerp(new Color(10, 14, 22), DayNight.Ambient, 0.15f));
        DrawBatch.Begin(spriteBatch);
        _terrain.Draw(spriteBatch, map, snapshot, camera, textures, pixel, worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer);
        _fog.Draw(spriteBatch, pixel, map, snapshot, camera, worldVw, worldVh, fogEnabled, localPlayer);
        _terrain.DrawProps(spriteBatch, map, snapshot, camera, textures, worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer);
        _sprites.Draw(spriteBatch, data, snapshot, camera, textures, pixel, playerColors, selected, friendlyPlayers, worldVw, worldVh, DayNight.Ambient, DayNight.ShadowOffset, fogEnabled, localPlayer, hoveredId);
        DrawMapRectBounds(spriteBatch, pixel, map, camera, worldVw, worldVh);
        if (tileGrid) {
            _terrain.DrawTileGrid(spriteBatch, pixel, map, camera, worldVw, worldVh);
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
        var px = map.HasPlayableRect ? map.PlayableX : 0;
        var py = map.HasPlayableRect ? map.PlayableY : 0;
        var pw = map.HasPlayableRect ? map.PlayableW : map.Width;
        var ph = map.HasPlayableRect ? map.PlayableH : map.Height;
        var inner = camera.MapPlayableRectView(px, py, pw, ph, vw, vh);
        var red = new Color(220, 36, 36);
        var blue = new Color(40, 120, 255);
        DrawClosedPoly(spriteBatch, pixel, outer, red, thickness: 3f);
        DrawClosedPoly(spriteBatch, pixel, inner, blue, thickness: 2f);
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
}
