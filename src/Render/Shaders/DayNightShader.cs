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

    public void FreezeAt(float timeOfDay) {
        Frozen = true;
        TimeOfDay = DebugDayClock.Wrap(timeOfDay);
        FrozenHour = DebugDayClock.HourOf(TimeOfDay);
    }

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
            var night = new Color(6, 8, 16);
            var dawn = new Color(255, 186, 128);
            var noon = Color.White;
            var dusk = new Color(255, 118, 64);
            const float nightEnd = 5f / 24f;
            const float dawnEnd = 7f / 24f;
            const float noonAt = 12f / 24f;
            const float duskStart = 18f / 24f;
            const float nightStart = 21f / 24f;
            if (t < nightEnd || t >= nightStart) {
                return night;
            }

            if (t < dawnEnd) {
                return Color.Lerp(night, dawn, (t - nightEnd) / (dawnEnd - nightEnd));
            }

            if (t < noonAt) {
                return Color.Lerp(dawn, noon, (t - dawnEnd) / (noonAt - dawnEnd));
            }

            if (t < duskStart) {
                return Color.Lerp(noon, dusk, (t - noonAt) / (duskStart - noonAt));
            }

            return Color.Lerp(dusk, night, (t - duskStart) / (nightStart - duskStart));
        }
    }

    /// <summary>
    ///     How hard the clock multiplies the world. Near 1 so night is sky-glow
    ///     silhouettes, not a blue wash. Local lights come later.
    /// </summary>
    public const float LightMix = 0.97f;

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
