using Microsoft.Xna.Framework;

namespace T1InvRec.Render.Shaders;

/*
 * File: src/Render/Shaders/DayNightShader.cs
 *
 * CPU day/night cycle: ambient tint + sun azimuth for blob-shadow offset.
 * - Full-screen shader lighting is deferred; this is the skeletal stand-in.
 */

/// <summary>Day/night tint and sun-shadow offset.</summary>
public sealed class DayNightCycle {
    public float MinutesPerCycle { get; init; } = 4f;
    public float TimeOfDay { get; private set; } = 0.35f;

    public void Update(float dt) {
        TimeOfDay = (TimeOfDay + dt / (MinutesPerCycle * 60f)) % 1f;
    }

    public Color Ambient {
        get {
            var t = TimeOfDay;
            if (t < 0.25f) {
                return Color.Lerp(new Color(40, 50, 90), new Color(255, 210, 160), t / 0.25f);
            }

            if (t < 0.5f) {
                return Color.Lerp(new Color(255, 210, 160), Color.White, (t - 0.25f) / 0.25f);
            }

            if (t < 0.75f) {
                return Color.Lerp(Color.White, new Color(255, 140, 80), (t - 0.5f) / 0.25f);
            }

            return Color.Lerp(new Color(255, 140, 80), new Color(40, 50, 90), (t - 0.75f) / 0.25f);
        }
    }

    public Vector2 ShadowOffset {
        get {
            var angle = TimeOfDay * MathF.PI * 2f;
            return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 10f;
        }
    }
}
