using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace T1InvRec.Audio.SFX;

/*
 * File: src/Audio/SFX/SfxPlayer.cs
 *
 * Positional SFX: stereo pan from on-screen X, volume from screen distance + zoom,
 * plus OpenAL Apply3D when the platform supports it.
 */

/// <summary>Positional SFX player.</summary>
public sealed class SfxPlayer {
    private readonly Dictionary<string, SoundEffect> _effects = new(StringComparer.OrdinalIgnoreCase);
    private AudioListener _listener = new();

    public void Load(string id, SoundEffect effect) => _effects[id] = effect;

    public void SetListener(Vector3 position, Vector3 forward, Vector3 up) {
        _listener.Position = position;
        _listener.Forward = forward;
        _listener.Up = up;
        _listener.Velocity = Vector3.Zero;
    }

    /// <summary>
    /// Plays a world SFX using camera framing: screen position drives pan/volume;
    /// estimated listener height follows zoom (zoomed out = higher / quieter distant).
    /// </summary>
    public void PlayPositional(
        string id,
        Vector3 worldTiles,
        Vector2 screenPos,
        int viewportWidth,
        int viewportHeight,
        float zoom,
        float baseVolume = 0.75f,
        float pitch = 0f) {
        if (!_effects.TryGetValue(id, out var effect)) {
            return;
        }

        var cx = viewportWidth * 0.5f;
        var cy = viewportHeight * 0.5f;
        var ndx = viewportWidth > 0 ? (screenPos.X - cx) / cx : 0f;
        var ndy = viewportHeight > 0 ? (screenPos.Y - cy) / cy : 0f;
        var pan = Math.Clamp(ndx, -1f, 1f);
        var screenDist = MathF.Sqrt(ndx * ndx + ndy * ndy);
        var zoomFactor = Math.Clamp(zoom, 0.35f, 2.2f);
        var distanceAtten = Math.Clamp(1.15f - screenDist * 0.55f, 0.15f, 1f);
        var zoomAtten = Math.Clamp(0.45f + zoomFactor * 0.35f, 0.35f, 1f);
        var volume = Math.Clamp(baseVolume * distanceAtten * zoomAtten, 0f, 1f);

        var instance = effect.CreateInstance();
        instance.Volume = volume;
        instance.Pan = pan;
        instance.Pitch = Math.Clamp(pitch, -1f, 1f);

        var height = Math.Clamp(6f / zoomFactor, 2.5f, 18f);
        var emitter = new AudioEmitter {
            Position = worldTiles,
            DopplerScale = 0f,
            Up = Vector3.Up,
            Forward = Vector3.Forward
        };
        try {
            instance.Apply3D(_listener, emitter);
            // Keep stereo pan from screen even if Apply3D partially overrides on some drivers.
            instance.Pan = pan;
            instance.Volume = volume;
            _ = height;
        } catch {
            // DesktopGL / OpenAL may ignore Apply3D; pan+volume already set.
        }

        instance.Play();
    }

    public void PlayUi(string id, float volume = 0.55f) {
        if (_effects.TryGetValue(id, out var effect)) {
            effect.Play(volume, 0f, 0f);
        }
    }

    public SoundEffectInstance? CreateLoop(string id, float volume) {
        if (!_effects.TryGetValue(id, out var effect)) {
            return null;
        }

        var instance = effect.CreateInstance();
        instance.IsLooped = true;
        instance.Volume = volume;
        return instance;
    }
}
