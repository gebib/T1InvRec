using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Effects;
using T1InvRec.Render.Shaders;
using T1InvRec.Data.World;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Terrain;

/*
 * File: src/Render/Terrain/TerrainRenderer.cs
 *
 * Draws 2:1 dimetric ground/water tiles and tree/ore overlays from MapDef + snapshot ore.
 */

/// <summary>Isometric terrain tile rendering. One tile per ground type so fields do not checkerboard.</summary>
public sealed class TerrainRenderer {
    private int _treeVariants;
    private bool _counted;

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
        if (!textures.TryGetValue("grass", out var grass) || !textures.TryGetValue("water", out var water)) {
            return;
        }

        textures.TryGetValue("dirt", out var dirt);
        var pad = (int)(IsometricCamera.TileWidth * camera.ViewScale) + 48;
        var (x0, y0) = camera.ScreenToTile(-pad, -pad, vw, vh);
        var (x1, y1) = camera.ScreenToTile(vw + pad, -pad, vw, vh);
        var (x2, y2) = camera.ScreenToTile(-pad, vh + pad, vw, vh);
        var (x3, y3) = camera.ScreenToTile(vw + pad, vh + pad, vw, vh);
        var minX = Math.Clamp(Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)) - 1, 0, map.Width);
        var maxX = Math.Clamp(Math.Max(Math.Max(x0, x1), Math.Max(x2, x3)) + 2, 0, map.Width);
        var minY = Math.Clamp(Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)) - 1, 0, map.Height);
        var maxY = Math.Clamp(Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)) + 2, 0, map.Height);
        var step = camera.ViewScale < 0.35f ? 2 : 1;
        var downed = DownedBridges(snapshot);

        for (var y = minY; y < maxY; y += step) {
            for (var x = minX; x < maxX; x += step) {
                var visible = !fogEnabled || snapshot.IsFogVisible(localPlayer, x, y, map.Width);
                var tile = map.TileAt(x, y);
                var pos = camera.WorldToView(WorldCoords.TileCenterFixed(x), WorldCoords.TileCenterFixed(y), vw, vh);
                var tint = visible ? DayNightCycle.Albedo(ambient) : Color.Black;
                if (tile == 'B' && downed.Contains(Pack(x, y))) {
                    tile = 'W';
                }

                var tex = tile switch {
                    'W' => water,
                    'D' or 'B' => dirt ?? grass,
                    _ => grass
                };
                DrawTile(spriteBatch, tex, pos, camera.ViewScale * step, tint);
            }
        }
    }

    public void DrawProps(
        SpriteBatch spriteBatch,
        MapDef map,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<string, Texture2D> textures,
        int vw,
        int vh,
        Color ambient,
        Vector2 shadowOffset,
        bool fogEnabled = false,
        int localPlayer = 0) {
        CountVariants(textures);
        textures.TryGetValue("ore", out var ore);
        textures.TryGetValue("oil", out var oil);
        textures.TryGetValue("waternode", out var waterNode);
        textures.TryGetValue("geo", out var geo);
        var pad = (int)(IsometricCamera.TileWidth * camera.ViewScale) + 48;
        var (x0, y0) = camera.ScreenToTile(-pad, -pad, vw, vh);
        var (x1, y1) = camera.ScreenToTile(vw + pad, -pad, vw, vh);
        var (x2, y2) = camera.ScreenToTile(-pad, vh + pad, vw, vh);
        var (x3, y3) = camera.ScreenToTile(vw + pad, vh + pad, vw, vh);
        var minX = Math.Clamp(Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)) - 1, 0, map.Width);
        var maxX = Math.Clamp(Math.Max(Math.Max(x0, x1), Math.Max(x2, x3)) + 2, 0, map.Width);
        var minY = Math.Clamp(Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)) - 1, 0, map.Height);
        var maxY = Math.Clamp(Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)) + 2, 0, map.Height);
        if (_treeVariants > 0 && camera.ViewScale >= 0.35f) {
            var cleared = snapshot.ClearedTrees;
            for (var y = minY; y < maxY; y++) {
                for (var x = minX; x < maxX; x++) {
                    if (map.TileAt(x, y) != 'T') {
                        continue;
                    }

                    var gone = false;
                    for (var i = 0; i < cleared.Count; i++) {
                        if (cleared[i].X == x && cleared[i].Y == y) {
                            gone = true;
                            break;
                        }
                    }

                    if (gone) {
                        continue;
                    }

                    var visible = !fogEnabled || snapshot.IsFogVisible(localPlayer, x, y, map.Width);
                    if (!visible) {
                        continue;
                    }

                    var tree = Variant(textures, "tree", _treeVariants, x, y);
                    if (tree is null) {
                        continue;
                    }

                    var pos = camera.WorldToView(WorldCoords.TileCenterFixed(x), WorldCoords.TileCenterFixed(y), vw, vh);
                    pos += TempestFieldFx.Shake(snapshot, WorldCoords.TileCenterFixed(x), WorldCoords.TileCenterFixed(y), x * 31 + y, camera.ViewScale);
                    DrawSprite(spriteBatch, tree, pos + shadowOffset, camera.ViewScale, new Color(0, 0, 0, 90));
                    DrawSprite(spriteBatch, tree, pos, camera.ViewScale, DayNightCycle.Albedo(ambient));
                }
            }
        }

        foreach (var node in snapshot.Ore) {
            if (fogEnabled && !snapshot.IsFogVisible(localPlayer, node.TileX, node.TileY, map.Width)) {
                continue;
            }

            var pos = camera.WorldToView(WorldCoords.TileCenterFixed(node.TileX), WorldCoords.TileCenterFixed(node.TileY), vw, vh);
            var nodeTex = node.Kind switch {
                "oil" when oil is not null => oil,
                "water" when waterNode is not null => waterNode,
                "geo" when geo is not null => geo,
                _ => ore
            };
            if (nodeTex is not null) {
                DrawSprite(spriteBatch, nodeTex, pos, camera.ViewScale, DayNightCycle.Albedo(ambient));
            }
        }
    }

    public void DrawTileGrid(SpriteBatch spriteBatch, Texture2D pixel, MapDef map, IsometricCamera camera, int vw, int vh) {
        var pad = (int)(IsometricCamera.TileWidth * camera.ViewScale) + 48;
        var (x0, y0) = camera.ScreenToTile(-pad, -pad, vw, vh);
        var (x1, y1) = camera.ScreenToTile(vw + pad, -pad, vw, vh);
        var (x2, y2) = camera.ScreenToTile(-pad, vh + pad, vw, vh);
        var (x3, y3) = camera.ScreenToTile(vw + pad, vh + pad, vw, vh);
        var minX = Math.Clamp(Math.Min(Math.Min(x0, x1), Math.Min(x2, x3)) - 1, 0, map.Width);
        var maxX = Math.Clamp(Math.Max(Math.Max(x0, x1), Math.Max(x2, x3)) + 2, 0, map.Width);
        var minY = Math.Clamp(Math.Min(Math.Min(y0, y1), Math.Min(y2, y3)) - 1, 0, map.Height);
        var maxY = Math.Clamp(Math.Max(Math.Max(y0, y1), Math.Max(y2, y3)) + 2, 0, map.Height);
        var line = new Color(255, 255, 255, 90);
        var hw = IsometricCamera.TileWidth * camera.ViewScale * 0.5f;
        var hh = IsometricCamera.TileHeight * camera.ViewScale * 0.5f;
        for (var y = minY; y < maxY; y++) {
            for (var x = minX; x < maxX; x++) {
                var pos = camera.WorldToView(WorldCoords.TileCenterFixed(x), WorldCoords.TileCenterFixed(y), vw, vh);
                var n = pos + new Vector2(0, -hh);
                var e = pos + new Vector2(hw, 0);
                var s = pos + new Vector2(0, hh);
                var w = pos + new Vector2(-hw, 0);
                DrawEdge(spriteBatch, pixel, n, e, line);
                DrawEdge(spriteBatch, pixel, e, s, line);
                DrawEdge(spriteBatch, pixel, s, w, line);
                DrawEdge(spriteBatch, pixel, w, n, line);
            }
        }
    }

    private static void DrawEdge(SpriteBatch spriteBatch, Texture2D pixel, Vector2 a, Vector2 b, Color color) {
        var d = b - a;
        var len = d.Length();
        if (len < 1f) {
            return;
        }

        spriteBatch.Draw(pixel, a, null, color, MathF.Atan2(d.Y, d.X), Vector2.Zero, new Vector2(len, 1.2f), SpriteEffects.None, 0f);
    }

    private void CountVariants(IReadOnlyDictionary<string, Texture2D> textures) {
        if (_counted) {
            return;
        }

        _treeVariants = CountStem(textures, "tree");
        _counted = true;
    }

    private static int CountStem(IReadOnlyDictionary<string, Texture2D> textures, string stem) {
        if (!textures.ContainsKey(stem)) {
            return 0;
        }

        var n = 1;
        while (n < 24 && textures.ContainsKey(stem + n)) {
            n++;
        }

        return n;
    }

    private static Texture2D? Variant(
        IReadOnlyDictionary<string, Texture2D> textures,
        string stem,
        int variants,
        int x,
        int y) {
        if (variants <= 0 || !textures.TryGetValue(stem, out var fallback)) {
            return null;
        }

        if (variants == 1) {
            return fallback;
        }

        var i = TileHash(x, y) % variants;
        return i == 0 ? fallback : textures[stem + i];
    }

    private static int TileHash(int x, int y) {
        var n = (uint)(x * 374761393 + y * 668265263);
        n = (n ^ (n >> 13)) * 1274126177u;
        return (int)(n & 0xFFFFFF);
    }

    private static void DrawTile(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color) {
        var scale = new Vector2(
            IsometricCamera.TileWidth / (float)tex.Width,
            IsometricCamera.TileHeight / (float)tex.Height) * zoom * 1.02f;
        var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
        spriteBatch.Draw(tex, pos, null, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }

    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, float zoom, Color color) {
        var origin = new Vector2(tex.Width * 0.5f, tex.Height - 16f);
        spriteBatch.Draw(tex, pos, null, color, 0f, origin, zoom, SpriteEffects.None, 0f);
    }

    private static HashSet<long> DownedBridges(SimSnapshot snapshot) {
        var set = new HashSet<long>();
        foreach (var bridge in snapshot.Bridges) {
            if (!bridge.Intact) {
                set.Add(Pack(bridge.TileX, bridge.TileY));
            }
        }

        return set;
    }

    private static long Pack(int x, int y) => ((long)y << 32) | (uint)x;
}
