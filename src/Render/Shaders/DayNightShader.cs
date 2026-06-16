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

    public void Unfreeze() {
        Frozen = false;
        FrozenHour = null;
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
            // Night stays a blue mood, not a blackout — sprites and trees must stay readable.
            var night = new Color(88, 102, 158);
            var dawn = new Color(255, 214, 168);
            var noon = Color.White;
            var dusk = new Color(255, 156, 96);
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

    /// <summary>Soft lighting for full-color art. Night tints; it does not multiply the sprite to black.</summary>
    public static Color Albedo(Color ambient) {
        return Color.Lerp(Color.White, ambient, 0.38f);
    }

    public Vector2 ShadowOffset {
        get {
            var angle = TimeOfDay * MathF.PI * 2f;
            return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 10f;
        }
    }
}
