using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using T1InvRec.Data.Prefs;

namespace T1InvRec.Audio.SFX;

/*
 * File: src/Audio/SFX/SfxPlayer.cs
 *
 * Positional SFX: stereo pan from camera X, volume from a wide RTS hear-circle
 * (on-screen loud, off-screen still present), plus a slight far-field dull mix.
 */

/// <summary>Positional SFX player.</summary>
public sealed class SfxPlayer {
    private readonly Dictionary<string, SoundEffect> _effects = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundEffect> _air = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SoundEffectInstance> _live = [];
    private AudioListener _listener = new();

    public int MaxVoices { get; set; } = 16;

    public bool Contains(string id) => _effects.ContainsKey(id);

    public void Load(string id, SoundEffect effect, SoundEffect? air = null) {
        _effects[id] = effect;
        if (air is not null) {
            _air[id] = air;
        } else {
            _air.Remove(id);
        }
    }

    public void Alias(string id, string source) {
        if (_effects.TryGetValue(source, out var effect)) {
            _effects[id] = effect;
        }

        if (_air.TryGetValue(source, out var air)) {
            _air[id] = air;
        }
    }

    public void SetListener(Vector3 position, Vector3 forward, Vector3 up) {
        _listener.Position = position;
        _listener.Forward = forward;
        _listener.Up = up;
        _listener.Velocity = Vector3.Zero;
    }

    public void Reap() {
        for (var i = _live.Count - 1; i >= 0; i--) {
            if (_live[i].State != SoundState.Stopped) {
                continue;
            }

            _live[i].Dispose();
            _live.RemoveAt(i);
        }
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

        var hear = WorldSfxHear.Gain(screenPos.X, screenPos.Y, viewportWidth, viewportHeight);
        if (hear < WorldSfxHear.MuteBelow) {
            return;
        }

        var pan = WorldSfxHear.Pan(screenPos.X, viewportWidth);
        var zoomFactor = Math.Clamp(zoom, 0.35f, 2.2f);
        var zoomAtten = Math.Clamp(0.62f + zoomFactor * 0.22f, 0.55f, 1f);
        var volume = Math.Clamp(baseVolume * hear * zoomAtten, 0f, 1f);
        var muffle = WorldSfxHear.Muffle(screenPos.X, screenPos.Y, viewportWidth, viewportHeight);
        var clampedPitch = Math.Clamp(pitch, -1f, 1f);
        _air.TryGetValue(id, out var air);
        if (air is null || muffle < 0.02f) {
            PlayVoice(effect, volume, pan, clampedPitch);
            return;
        }

        PlayVoice(effect, volume * (1f - muffle), pan, clampedPitch);
        PlayVoice(air, volume * muffle, pan, clampedPitch);
    }

    public void PlayUi(string id, float volume = 0.55f, float pitch = 0f, float pan = 0f) {
        if (!_effects.TryGetValue(id, out var effect)) {
            return;
        }

        effect.Play(
            Math.Clamp(volume, 0f, 1f),
            Math.Clamp(pitch, -1f, 1f),
            Math.Clamp(pan, -1f, 1f));
    }

    private void PlayVoice(SoundEffect effect, float volume, float pan, float pitch) {
        if (volume < 0.01f) {
            return;
        }

        var instance = effect.CreateInstance();
        instance.Volume = Math.Clamp(volume, 0f, 1f);
        instance.Pan = Math.Clamp(pan, -1f, 1f);
        instance.Pitch = pitch;
        Remember(instance);
        instance.Play();
    }

    public SoundEffectInstance? CreateOneShot(string id, float volume) {
        if (!_effects.TryGetValue(id, out var effect)) {
            return null;
        }

        var instance = effect.CreateInstance();
        instance.IsLooped = false;
        instance.Volume = Math.Clamp(volume, 0f, 1f);
        return instance;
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

    private void Remember(SoundEffectInstance instance) {
        var cap = Math.Max(8, MaxVoices);
        while (_live.Count >= cap) {
            _live[0].Stop();
            _live[0].Dispose();
            _live.RemoveAt(0);
        }

        _live.Add(instance);
    }
}
