using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Render.Camera;

namespace T1InvRec.Render.Effects;

/*
 * File: src/Render/Effects/VfxRenderer.cs
 *
 * Rough expanding-ring explosions for superweapons, unit deaths, and burning wrecks.
 */

/// <summary>Transient combat VFX from sim world events.</summary>
public sealed class VfxRenderer {
    private readonly List<Burst> _bursts = [];

    public void Push(string kind, int worldX, int worldY) {
        var life = kind is "sw_fire" or "explode" ? 0.75f : 0.5f;
        var rings = kind is "sw_fire" or "explode" ? 3 : 2;
        _bursts.Add(new Burst {
            X = worldX,
            Y = worldY,
            Age = 0f,
            Life = life,
            Kind = kind,
            Rings = rings
        });
    }

    public void Tick(float dt) {
        for (var i = _bursts.Count - 1; i >= 0; i--) {
            var burst = _bursts[i];
            burst.Age += dt;
            if (burst.Age >= burst.Life) {
                _bursts.RemoveAt(i);
            } else {
                _bursts[i] = burst;
            }
        }
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, IsometricCamera camera, int vw, int vh) {
        foreach (var burst in _bursts) {
            var t = Math.Clamp(burst.Age / burst.Life, 0f, 1f);
            var pos = camera.WorldToView(burst.X, burst.Y, vw, vh);
            for (var r = 0; r < burst.Rings; r++) {
                var delay = r * 0.12f;
                var local = Math.Clamp((t - delay) / Math.Max(0.01f, 1f - delay), 0f, 1f);
                if (local <= 0f) {
                    continue;
                }

                var radius = (28f + local * (burst.Kind is "sw_fire" ? 220f : 110f) + r * 18f) * camera.ViewScale;
                var alpha = (byte)Math.Clamp((1f - local) * 210f, 0, 255);
                var color = burst.Kind switch {
                    "burn" => new Color((byte)255, (byte)(90 + r * 20), (byte)20, alpha),
                    "sw_fire" => new Color((byte)255, (byte)(220 - r * 40), (byte)80, alpha),
                    _ => new Color((byte)255, (byte)(180 - r * 30), (byte)40, alpha)
                };
                DrawRing(spriteBatch, pixel, pos, radius, color, Math.Max(2f, 5f * camera.ViewScale));
            }
        }
    }

    private static void DrawRing(SpriteBatch spriteBatch, Texture2D pixel, Vector2 center, float radius, Color color, float thickness) {
        const int segments = 16;
        Vector2 prev = default;
        for (var i = 0; i <= segments; i++) {
            var a = i * (MathF.PI * 2f / segments);
            var p = center + new Vector2(MathF.Cos(a), MathF.Sin(a) * 0.5f) * radius;
            if (i > 0) {
                var d = p - prev;
                var len = d.Length();
                if (len >= 1f) {
                    spriteBatch.Draw(pixel, prev, null, color, MathF.Atan2(d.Y, d.X), Vector2.Zero, new Vector2(len, thickness), SpriteEffects.None, 0f);
                }
            }

            prev = p;
        }
    }

    private struct Burst {
        public int X;
        public int Y;
        public float Age;
        public float Life;
        public string Kind;
        public int Rings;
    }
}
