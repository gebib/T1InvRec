using Microsoft.Xna.Framework;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.World;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Effects;

/// <summary>Screen shake for everything inside a critical Tempest field.</summary>
public static class TempestFieldFx {
    public static Vector2 Shake(SimSnapshot snapshot, int worldX, int worldY, int id, float viewScale) {
        var ox = 0f;
        var oy = 0f;
        foreach (var building in snapshot.Buildings) {
            if (building.OverloadTicks < SuperweaponSystem.OverloadStartTicks) {
                continue;
            }

            var cx = BuildingFootprint.WorldX(building.TileX, building.FootprintW);
            var cy = BuildingFootprint.WorldY(building.TileY, building.FootprintH);
            var dx = (worldX - cx) / (float)FixedVector2.UnitsPerTile;
            var dy = (worldY - cy) / (float)FixedVector2.UnitsPerTile;
            var dist = MathF.Sqrt(dx * dx + dy * dy);
            var radius = SuperweaponSystem.OverloadShakeRadiusTiles;
            if (dist > radius) {
                continue;
            }

            var held = SuperweaponSystem.OverloadHeldTicks(building.OverloadTicks);
            var falloff = 1f - dist / radius;
            var mag = Math.Min(12f, 2.5f + held * 0.045f) * falloff * viewScale;
            var phase = snapshot.Tick * 0.95f + id + building.Id.Value * 0.17f;
            ox += MathF.Sin(phase) * mag;
            oy += MathF.Cos(phase * 1.21f) * mag * 0.62f;
        }

        return new Vector2(ox, oy);
    }
}
