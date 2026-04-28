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
    public bool Frozen { get; private set; }
    public int? FrozenHour { get; private set; }

    public void FreezeAtHour(int hour) {
        var h = Math.Clamp(hour, 0, 23);
        Frozen = true;
        FrozenHour = h;
        TimeOfDay = h / 24f;
    }

    public void Update(float dt, float speed = 1f) {
        if (Frozen) {
            return;
        }

        var scale = speed <= 0f ? 0f : speed;
        TimeOfDay = (TimeOfDay + dt * scale / (MinutesPerCycle * 60f)) % 1f;
        if (TimeOfDay < 0f) {
            TimeOfDay += 1f;
        }
    }

    public string ClockText {
        get {
            var total = (int)MathF.Floor(TimeOfDay * 24f * 60f);
            if (total < 0) {
                total = 0;
            }

            total %= 24 * 60;
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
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
