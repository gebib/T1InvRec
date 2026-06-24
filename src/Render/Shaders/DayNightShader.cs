using Microsoft.Xna.Framework;
using T1InvRec.Data.Debug;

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

    public void FreezeAtHour(int hour) => FreezeAt(DebugDayClock.AtHour(hour));

    /// <summary>Pin clock and lighting at this time. The cycle does not advance until <see cref="Unfreeze"/>.</summary>
    public void FreezeAt(float timeOfDay) {
        Frozen = true;
        TimeOfDay = DebugDayClock.Wrap(timeOfDay);
        FrozenHour = DebugDayClock.HourOf(TimeOfDay);
    }

    /// <summary>Jump the clock (match start, or after <c>time_of_day false</c>). The cycle keeps running.</summary>
    public void SetTime(float timeOfDay) {
        Frozen = false;
        FrozenHour = null;
        TimeOfDay = DebugDayClock.Wrap(timeOfDay);
    }

    public void Unfreeze() {
        Frozen = false;
        FrozenHour = null;
    }

    /// <summary>
    ///     Real-time seconds the clock and lighting should advance from
    ///     <c>day_night_speed</c>. <c>freeze_the_game</c> holds both at zero.
    /// </summary>
    public static float ScaledStep(float realSeconds, float speed, bool hold) {
        if (hold || realSeconds <= 0f) {
            return 0f;
        }

        return realSeconds * (speed <= 0f ? 0f : speed);
    }

    public void Update(float dt, float speed = 1f) {
        if (Frozen) {
            return;
        }

        var scale = speed <= 0f ? 0f : speed;
        TimeOfDay = DebugDayClock.Wrap(TimeOfDay + dt * scale / (MinutesPerCycle * 60f));
    }

    public string ClockText => DebugDayClock.Format(TimeOfDay);

    public Color Ambient {
        get {
            var t = TimeOfDay;
            var night = new Color(28, 36, 78);
            var dawn = new Color(255, 186, 128);
            var noon = Color.White;
            var dusk = new Color(255, 118, 64);
            if (t < 0.25f) {
                return Color.Lerp(night, dawn, t / 0.25f);
            }

            if (t < 0.5f) {
                return Color.Lerp(dawn, noon, (t - 0.25f) / 0.25f);
            }

            if (t < 0.75f) {
                return Color.Lerp(noon, dusk, (t - 0.5f) / 0.25f);
            }

            return Color.Lerp(dusk, night, (t - 0.75f) / 0.25f);
        }
    }

    /// <summary>How much the clock tints the world. Lighting is always on; night is dark, not off.</summary>
    public const float LightMix = 0.82f;

    /// <summary>Clock lighting. Night darkens the art; it does not disable the light pass.</summary>
    public static Color Albedo(Color ambient) {
        return Color.Lerp(Color.White, ambient, LightMix);
    }

    public Vector2 ShadowOffset {
        get {
            var angle = TimeOfDay * MathF.PI * 2f;
            return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 10f;
        }
    }
}
