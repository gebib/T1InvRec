using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Definitions;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.FogOfWar;

/*
 * File: src/Render/FogOfWar/FogOfWarRenderer.cs
 *
 * Binary fog overlay: unseen tiles are fully black. No explored shroud.
 */

/// <summary>Draws binary fog over isometric tiles.</summary>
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
        if (!fogEnabled) {
            return;
        }

        for (var y = 0; y < map.Height; y++) {
            for (var x = 0; x < map.Width; x++) {
                if (snapshot.IsFogVisible(localPlayer, x, y, map.Width)) {
                    continue;
                }

                var pos = camera.WorldToView(x * 1024 + 512, y * 1024 + 512, vw, vh);
                var dest = new Rectangle(
                    (int)(pos.X - IsometricCamera.TileWidth / 2f * camera.ViewScale),
                    (int)(pos.Y - IsometricCamera.TileHeight / 2f * camera.ViewScale),
                    (int)(IsometricCamera.TileWidth * camera.ViewScale),
                    (int)(IsometricCamera.TileHeight * camera.ViewScale));
                spriteBatch.Draw(pixel, dest, Color.Black);
            }
        }
    }
}
