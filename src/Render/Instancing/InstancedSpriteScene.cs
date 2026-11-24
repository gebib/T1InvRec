using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;
using T1InvRec.Render.Camera;
using T1InvRec.Render.Effects;
using T1InvRec.Render.Shaders;
using T1InvRec.Render.Sprites;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Instancing;

/*
 * File: src/Render/Instancing/InstancedSpriteScene.cs
 *
 * Single manager pass: snapshot → screen → cull → instance buffer.
 * There is no per-unit MonoGame Drawable.Update. Formation, steering, and
 * facing stay in Sim; this only reads SnapshotUnit.X/Y/Facing/Moving/Firing.
 */

/// <summary>Fills <see cref="InstancedSpriteRenderer"/> from a sim snapshot.</summary>
public static class InstancedSpriteScene {
    /// <summary>
    /// Writes every on-screen unit body (and a shadow if there is room) then
    /// flushes. Returns false when the GPU path is unavailable so the caller
    /// can keep SpriteBatch unit bodies.
    /// </summary>
    public static bool SubmitUnits(
        InstancedSpriteRenderer gpu,
        GraphicsDevice device,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<string, Texture2D> textures,
        IReadOnlyDictionary<int, Color> playerColors,
        int vw,
        int vh,
        Color ambient,
        Vector2 shadowOffset,
        bool fogEnabled,
        int localPlayer,
        TeamColorPass teamColor) {
        if (!gpu.CanDraw) {
            return false;
        }

        gpu.Begin();
        var lod = UnitSpriteSheets.LodDirs(camera.Zoom, snapshot.Units.Count);
        var zoom = camera.ViewScale;
        var scale = new Vector2(zoom, zoom);
        ViewCull.UnitPad(zoom, out var padX, out var padY);
        var allowShadow = snapshot.Units.Count <= 8_000;

        foreach (var unit in snapshot.Units) {
            var ux = WorldCoords.FixedToTile(unit.X);
            var uy = WorldCoords.FixedToTile(unit.Y);
            if (fogEnabled && unit.PlayerId != localPlayer
                && !snapshot.IsFogVisible(localPlayer, ux, uy, snapshot.MapWidth)) {
                continue;
            }

            if (!WorldSprite.TryUnit(data, textures, unit, snapshot.Tick, lod, out var atlas, out var source, out var origin, out var flip)) {
                continue;
            }

            var pos = camera.WorldToView(unit.X, unit.Y, vw, vh);
            pos = IsometricCamera.SnapSprite(pos + TempestFieldFx.Shake(snapshot, unit.X, unit.Y, unit.Id.Value, zoom));
            if (!ViewCull.OnScreen(pos, padX, padY, vw, vh)) {
                continue;
            }

            var team = playerColors.GetValueOrDefault(unit.PlayerId, Color.White);
            var color = teamColor.Paint(team);
            if (unit.Wrecking) {
                color = Color.Lerp(color, new Color(255, 80, 16), 0.65f);
            }

            var flipX = flip == SpriteEffects.FlipHorizontally;
            if (allowShadow && gpu.HasRoom(2)) {
                gpu.DrawSprite(
                    atlas, pos + shadowOffset, 0f, scale, source, TeamColorPass.Shadow(90), origin, flipX,
                    InstancedSpriteRenderer.LayerShadow);
            }

            if (!gpu.HasRoom(1)) {
                break;
            }

            gpu.DrawSprite(
                atlas, pos, 0f, scale, source, color, origin, flipX, InstancedSpriteRenderer.LayerBody);
        }

        gpu.Flush(
            TeamColorPass.SpriteProjection(vw, vh, device.UseHalfPixelOffset),
            DayNightCycle.Albedo(ambient).ToVector3());
        return true;
    }
}
