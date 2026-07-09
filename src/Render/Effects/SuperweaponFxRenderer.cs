using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Render.Camera;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Render.Effects;

/// <summary>Charge spirals on superweapon buildings and traveling bolts.</summary>
public sealed class SuperweaponFxRenderer {
    public void Draw(
        SpriteBatch batch,
        Texture2D pixel,
        DefinitionRegistry data,
        SimSnapshot snapshot,
        IsometricCamera camera,
        IReadOnlyDictionary<int, Color> playerColors,
        int vw,
        int vh,
        float time) {
        foreach (var building in snapshot.Buildings) {
            if (building.BuildRemaining > 0 || !data.TryGetBuilding(building.DefId, out var def) || !def.IsSuperweapon) {
                continue;
            }

            var kind = KindOf(building.DefId);
            var max = Math.Max(1, data.Weapon(def.WeaponId)?.CooldownTicks ?? 1);
            var charged = building.Cooldown <= 0 ? 1f : Math.Clamp(1f - building.Cooldown / (float)max, 0.05f, 1f);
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
            DrawCharge(batch, pixel, pos, kind, charged, camera.ViewScale, time, team);
            if (building.OverloadTicks >= SuperweaponSystem.OverloadStartTicks && kind == "tempest") {
                DrawField(batch, pixel, pos, building.OverloadTicks, camera.ViewScale, time);
            }
        }

        foreach (var bolt in snapshot.SuperweaponBolts) {
            var pos = camera.WorldToView(bolt.X, bolt.Y, vw, vh);
            var team = playerColors.GetValueOrDefault(bolt.PlayerId, Color.White);
            DrawBolt(batch, pixel, pos, bolt.Kind, bolt.Size, camera.ViewScale, time, team);
        }
    }

    private static void DrawCharge(
        SpriteBatch batch,
        Texture2D pixel,
        Vector2 pos,
        string kind,
        float charged,
        float scale,
        float time,
        Color team) {
        var radius = (10f + charged * 42f) * scale;
        var color = KindColor(kind, team);
        var spin = time * (2f + charged * 8f);
        var rings = kind == "tempest" ? 5 : 3;
        for (var r = 0; r < rings; r++) {
            var a = spin + r * 0.9f;
            var rad = radius * (0.35f + r * 0.18f);
            DrawRing(batch, pixel, pos, rad, new Color(color.R, color.G, color.B, (byte)(40 + charged * 120)), Math.Max(1.5f, 3f * scale), a);
        }

        if (kind == "tempest") {
            batch.Draw(pixel, pos, null, new Color((byte)210, (byte)200, (byte)170, (byte)(50 + charged * 80)), spin, new Vector2(0.5f, 0.5f), new Vector2(radius * 0.35f, radius * 1.6f), SpriteEffects.None, 0f);
        }

        if (charged < 0.999f) {
            return;
        }

        var pulse = 0.55f + 0.45f * (0.5f + 0.5f * MathF.Sin(time * 7f));
        DrawRing(
            batch,
            pixel,
            pos,
            radius * (1.08f + 0.14f * pulse),
            new Color(color.R, color.G, color.B, (byte)(100 + pulse * 130)),
            Math.Max(2.5f, 5.5f * scale),
            time * 3.2f);
        DrawRing(
            batch,
            pixel,
            pos,
            radius * 0.42f,
            new Color((byte)255, (byte)236, (byte)96, (byte)(140 + pulse * 90)),
            Math.Max(2f, 4f * scale),
            -time * 5f);
        var pip = pos + new Vector2(0f, -radius * 0.92f);
        var pipSize = (5f + pulse * 6f) * scale;
        batch.Draw(
            pixel,
            pip,
            null,
            new Color((byte)255, (byte)240, (byte)80, (byte)(190 + pulse * 60)),
            0f,
            new Vector2(0.5f, 0.5f),
            new Vector2(pipSize, pipSize),
            SpriteEffects.None,
            0f);
    }

    private static void DrawField(SpriteBatch batch, Texture2D pixel, Vector2 pos, int overloadTicks, float scale, float time) {
        var held = SuperweaponSystem.OverloadHeldTicks(overloadTicks);
        var radius = SuperweaponSystem.OverloadFieldRadiusTiles(overloadTicks) * 18f * scale;
        var pulse = 0.7f + 0.3f * (0.5f + 0.5f * MathF.Sin(time * 9f));
        var dust = new Color((byte)48, (byte)36, (byte)22, (byte)Math.Clamp(40 + held, 40, 140));
        batch.Draw(pixel, pos, null, dust, 0f, new Vector2(0.5f, 0.5f), new Vector2(radius * 2.2f * pulse, radius * 1.2f * pulse), SpriteEffects.None, 0f);
        DrawRing(batch, pixel, pos, radius * pulse, new Color((byte)210, (byte)170, (byte)90, (byte)Math.Clamp(70 + held, 70, 180)), Math.Max(2f, 4f * scale), time * 6f);
        DrawRing(batch, pixel, pos, radius * 0.62f, new Color((byte)160, (byte)80, (byte)40, (byte)90), Math.Max(3f, 6f * scale), -time * 4f);
        DrawRing(batch, pixel, pos, radius * 1.15f, new Color((byte)90, (byte)70, (byte)40, (byte)50), Math.Max(2f, 5f * scale), time * 2.2f);
    }

    private static void DrawBolt(
        SpriteBatch batch,
        Texture2D pixel,
        Vector2 pos,
        string kind,
        int size,
        float scale,
        float time,
        Color team) {
        var radius = Math.Max(8, size) * scale;
        var color = KindColor(kind, team);
        DrawRing(batch, pixel, pos, radius, color, Math.Max(2f, 4f * scale), time * 10f);
        DrawRing(batch, pixel, pos, radius * 0.55f, new Color(255, 255, 255, 160), Math.Max(1.5f, 3f * scale), -time * 14f);
        if (kind == "tempest") {
            batch.Draw(pixel, pos, null, new Color(180, 160, 120, 140), time * 12f, new Vector2(0.5f, 0.5f), new Vector2(radius * 0.25f, radius * 1.8f), SpriteEffects.None, 0f);
        }
    }

    private static Color KindColor(string kind, Color team) {
        return kind switch {
            "tempest" => new Color(210, 190, 140, 220),
            "tsar" => new Color(255, 170, 40, 230),
            "swarm" => new Color(80, 220, 90, 220),
            "gravity" => new Color(160, 90, 255, 220),
            "horizon" => new Color(40, 80, 255, 220),
            _ => new Color((byte)Math.Min(255, team.R + 80), (byte)(team.G / 2), (byte)255, (byte)230)
        };
    }

    private static string KindOf(string defId) {
        if (defId.Contains("tempest", StringComparison.OrdinalIgnoreCase)) {
            return "tempest";
        }

        if (defId.Contains("tsar", StringComparison.OrdinalIgnoreCase)) {
            return "tsar";
        }

        if (defId.Contains("swarm", StringComparison.OrdinalIgnoreCase)) {
            return "swarm";
        }

        if (defId.Contains("gravity", StringComparison.OrdinalIgnoreCase)) {
            return "gravity";
        }

        if (defId.Contains("horizon", StringComparison.OrdinalIgnoreCase)) {
            return "horizon";
        }

        return "antimatter";
    }

    private static void DrawRing(SpriteBatch batch, Texture2D pixel, Vector2 center, float radius, Color color, float thickness, float phase) {
        const int segments = 18;
        Vector2 prev = default;
        for (var i = 0; i <= segments; i++) {
            var a = phase + i * (MathF.PI * 2f / segments);
            var p = center + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.55f) * radius;
            if (i > 0) {
                var d = p - prev;
                var len = d.Length();
                if (len >= 1f) {
                    batch.Draw(pixel, prev, null, color, MathF.Atan2(d.Y, d.X), Vector2.Zero, new Vector2(len, thickness), SpriteEffects.None, 0f);
                }
            }

            prev = p;
        }
    }
}
