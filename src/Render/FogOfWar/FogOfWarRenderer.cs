using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.FogOfWar;

/*
 * File: src/Render/FogOfWar/FogOfWarRenderer.cs
 *
 * Unseen tiles are already drawn black by TerrainRenderer (iso diamonds).
 * Do not overlay axis-aligned black rectangles — those AABBs overlap neighboring
 * visible diamonds and paint trees, units, and bases black.
 */

/// <summary>Fog of war is applied per iso tile in terrain/entity draws.</summary>
public sealed class FogOfWarRenderer {
    public void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        MapDef map,
        SimSnapshot snapshot,
        IsometricCamera camera,
        int vw,
        int vh,
        bool fogEnabled,
        int localPlayer) {
        _ = (spriteBatch, pixel, map, snapshot, camera, vw, vh, fogEnabled, localPlayer);
    }
}
