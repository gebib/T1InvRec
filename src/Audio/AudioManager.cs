using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using T1InvRec.Audio.SFX;
using T1InvRec.Audio.Voice;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Prefs;

namespace T1InvRec.Audio;

/*
 * File: src/Audio/AudioManager.cs
 *
 * SFX, voice barks, menu ambient, and match golf-course bed. World SFX are camera-aware.
 */

/// <summary>Central audio host for the vertical slice.</summary>
public sealed class AudioManager {
    public SfxPlayer Sfx { get; } = new();
    public UnitBarkPlayer UnitBarks { get; } = new();
    private SoundEffectInstance? _music;
    private SoundEffectInstance? _announcer;
    private string? _musicId;
    private UserPrefs _mix = new();
    private readonly Dictionary<string, List<string>> _worldPools = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _sfxRng = new();
    private readonly BarkGate _barks = new();
    private readonly List<PendingBark> _pendingBarks = [];
    private float _harvestCooldown;
    private int _viewW = 1920;
    private int _viewH = 1080;
    private float _zoom = 1f;

    public void ApplyPrefs(UserPrefs prefs) {
        _mix.CopyFrom(prefs);
        Sfx.MaxVoices = Math.Max(8, prefs.MaxAudioChannels);
        ApplyMusicVolume();
    }

    public void LoadFrom(string contentRoot) {
        void Add(string id, bool air, params string[] rels) {
            foreach (var rel in rels) {
                var path = Path.Combine(contentRoot, rel);
                if (!File.Exists(path)) {
                    continue;
                }

                LoadClip(id, File.ReadAllBytes(path), air);
                RegisterWorldClip(id);
                return;
            }
        }

        Add("click", air: true, Path.Combine("_disposable", "audio", "ui_click_disposable.wav"));
        Add("ui_hover", air: false, Path.Combine("_disposable", "audio", "ui_hover_disposable.wav"));
        Add("confirm", air: true, Path.Combine("_disposable", "audio", "ui_confirm_disposable.wav"));
        Add("pickup", air: false, Path.Combine("_disposable", "audio", "pickup_disposable.wav"));
        Add("explode", air: true, Path.Combine("_disposable", "audio", "explode_disposable.wav"));
        Add("sw_tempest", air: true, Path.Combine("_disposable", "audio", "sw_tempest_disposable.wav"));
        Add("sw_antimatter", air: true, Path.Combine("_disposable", "audio", "sw_antimatter_disposable.wav"));
        Add("sw_tsar", air: true, Path.Combine("_disposable", "audio", "sw_tsar_disposable.wav"));
        Add("sw_swarm", air: true, Path.Combine("_disposable", "audio", "sw_swarm_disposable.wav"));
        Add("sw_gravity", air: true, Path.Combine("_disposable", "audio", "sw_gravity_disposable.wav"));
        Add("sw_horizon", air: true, Path.Combine("_disposable", "audio", "sw_horizon_disposable.wav"));
        Add("sw_overload", air: true, Path.Combine("_disposable", "audio", "sw_overload_disposable.wav"));
        Add("sw_tempest_alarm", air: true, Path.Combine("_disposable", "audio", "sw_tempest_alarm_disposable.wav"));
        Add("harvest", air: true, Path.Combine("_disposable", "audio", "harvest_disposable.wav"));
        Add("deposit", air: true, Path.Combine("_disposable", "audio", "deposit_disposable.wav"));
        Add("menu", air: false, Path.Combine("_disposable", "audio", "menu_disposable.wav"));
        Add("skirmish", air: false, Path.Combine("_disposable", "audio", "match_disposable.wav"));
        if (!Sfx.Contains("pickup")) {
            Sfx.Alias("pickup", "click");
        }

        foreach (var id in new[] { "sw_tempest", "sw_antimatter", "sw_tsar", "sw_swarm", "sw_gravity", "sw_horizon", "sw_overload", "sw_tempest_alarm" }) {
            if (!Sfx.Contains(id)) {
                Sfx.Alias(id, "explode");
            }
        }

        var audioDir = Path.Combine(contentRoot, "_disposable", "audio");
        if (Directory.Exists(audioDir)) {
            foreach (var file in Directory.GetFiles(audioDir, "shot*_disposable.wav")
                         .Concat(Directory.GetFiles(audioDir, "harvest*_disposable.wav"))) {
                var stem = Path.GetFileNameWithoutExtension(file);
                var id = stem.EndsWith("_disposable", StringComparison.OrdinalIgnoreCase)
                    ? stem[..^"_disposable".Length]
                    : stem;
                LoadClip(id, File.ReadAllBytes(file), air: true);
                RegisterWorldClip(id);
            }
        }
        var voice = Path.Combine(contentRoot, "Audio", "Voice");
        if (Directory.Exists(voice)) {
            foreach (var file in Directory.GetFiles(voice, "*.wav", SearchOption.AllDirectories)) {
                var id = Path.GetFileNameWithoutExtension(file);
                LoadClip(id, File.ReadAllBytes(file), air: false);
            }
        }

        var unitVoice = Path.Combine(contentRoot, "_disposable", "audio", "voice");
        if (Directory.Exists(unitVoice)) {
            foreach (var file in Directory.GetFiles(unitVoice, "*.wav", SearchOption.AllDirectories)) {
                var id = Path.GetFileNameWithoutExtension(file);
                LoadClip(id, File.ReadAllBytes(file), air: true);
                var parts = id.Split('.');
                if (parts.Length >= 3) {
                    UnitBarks.Add(parts[0], parts[1], id);
                }
            }
        }
    }

    private void LoadClip(string id, byte[] wav, bool air) {
        using var stream = new MemoryStream(wav);
        var dry = SoundEffect.FromStream(stream);
        Sfx.Load(id, dry, air ? WavAir.FarCopy(wav) : null);
    }

    public void PlayMusic(string id) {
        if (_musicId == id) {
            ApplyMusicVolume();
            return;
        }

        _music?.Stop();
        _music?.Dispose();
        _music = Sfx.CreateLoop(id, AudioMixer.Music(_mix, id == "menu"));
        _musicId = id;
        _music?.Play();
    }

    private bool MenuBed => string.Equals(_musicId, "menu", StringComparison.OrdinalIgnoreCase);

    private void ApplyMusicVolume() {
        if (_music is null) {
            return;
        }

        _music.Volume = AudioMixer.Music(_mix, MenuBed);
    }

    public void Update(float dt) {
        var step = Math.Max(0f, dt);
        _barks.Tick(step);
        if (_harvestCooldown > 0f) {
            _harvestCooldown -= step;
        }

        Sfx.Reap();
        for (var i = _pendingBarks.Count - 1; i >= 0; i--) {
            var pending = _pendingBarks[i];
            var left = pending.Delay - step;
            if (left > 0f) {
                _pendingBarks[i] = pending with { Delay = left };
                continue;
            }

            PlayPositional(pending.Id, pending.WorldX, pending.WorldY, pending.Screen, pending.Volume, pending.Pitch);
            _pendingBarks.RemoveAt(i);
        }
    }

    public void SetWorldView(int viewportWidth, int viewportHeight, float zoom) {
        _viewW = Math.Max(1, viewportWidth);
        _viewH = Math.Max(1, viewportHeight);
        _zoom = zoom;
    }

    public void UpdateListener(int lookWorldX, int lookWorldY, float zoom) {
        var z = Math.Clamp(zoom, 0.35f, 2.2f);
        var height = Math.Clamp(6f / z, 2.5f, 18f);
        var pos = new Vector3(lookWorldX / 1024f, height, lookWorldY / 1024f);
        var forward = Vector3.Normalize(new Vector3(0f, -1f, 0.35f));
        Sfx.SetListener(pos, forward, Vector3.Up);
    }

    public static bool IsBaseControl(string kind) {
        return kind is "unit_ready" or "construction_complete" or "not_enough_resources" or "training"
            or "place" or "repair" or "sell";
    }

    public static bool IsAnnouncer(string kind) {
        if (kind.StartsWith("sw_detected_", StringComparison.Ordinal)) {
            return true;
        }

        return kind is "unit_ready" or "construction_complete" or "not_enough_resources" or "training"
            or "battle_control_online" or "you_are_victorious" or "you_have_lost"
            or "sir" or "yes_sir" or "acknowledged";
    }

    public static string DetectedClip(string kind, FactionId faction, Func<string, bool>? hasClip = null) {
        var sw = kind.StartsWith("sw_detected_", StringComparison.Ordinal) ? kind["sw_detected_".Length..] : kind;
        var tag = faction == FactionId.ACF ? "acf" : faction == FactionId.UFO_Kethrani ? "ufo" : "naaf";
        var named = "sw_detected_" + sw + "_" + tag;
        if (hasClip is null || hasClip(named)) {
            return named;
        }

        var shared = "sw_detected_" + sw;
        return hasClip(shared) ? shared : "construction_complete";
    }

    public void PlayWorld(string kind, int worldX, int worldY, Vector2 screenPos, int viewportWidth, int viewportHeight, float zoom) {
        var id = ResolveWorldId(kind);
        if (IsAnnouncer(id)) {
            PlayAnnouncer(id);
            return;
        }

        if (string.Equals(kind, "harvest", StringComparison.OrdinalIgnoreCase)) {
            if (_harvestCooldown > 0f) {
                return;
            }

            _harvestCooldown = 1f;
        }

        if (!WorldSfxHear.InRange(screenPos.X, screenPos.Y, viewportWidth, viewportHeight)) {
            return;
        }

        var worldTiles = new Vector3(worldX / 1024f, 0f, worldY / 1024f);
        var isShot = kind.StartsWith("shot", StringComparison.OrdinalIgnoreCase);
        var isHarvest = string.Equals(kind, "harvest", StringComparison.OrdinalIgnoreCase);
        var pitch = isShot && !kind.StartsWith("shot_cannon", StringComparison.OrdinalIgnoreCase)
            ? (float)(_sfxRng.NextDouble() * 0.16 - 0.08)
            : isShot
                ? (float)(_sfxRng.NextDouble() * 0.08 - 0.10)
                : isHarvest
                    ? (float)(_sfxRng.NextDouble() * 0.10 - 0.04)
                    : 0f;
        var volume = AudioMixer.WorldSfx(
            _mix,
            isHarvest
                ? 0.82f
                : kind.StartsWith("shot_cannon", StringComparison.OrdinalIgnoreCase) ? 0.92f : AudioMixer.WorldSfxBase);
        Sfx.PlayPositional(id, worldTiles, screenPos, viewportWidth, viewportHeight, zoom, volume, pitch);
    }

    private void PlayPositional(string id, int worldX, int worldY, Vector2 screen, float volume, float pitch) {
        if (!WorldSfxHear.InRange(screen.X, screen.Y, _viewW, _viewH)) {
            return;
        }

        var worldTiles = new Vector3(worldX / 1024f, 0f, worldY / 1024f);
        Sfx.PlayPositional(id, worldTiles, screen, _viewW, _viewH, _zoom, volume, pitch);
    }

    private void RegisterWorldClip(string id) {
        string? pool = null;
        if (id.StartsWith("shot", StringComparison.OrdinalIgnoreCase)) {
            pool = id;
            var cut = id.LastIndexOf('_');
            if (cut > 4 && int.TryParse(id[(cut + 1)..], out _)) {
                pool = id[..cut];
            }
        } else if (id.StartsWith("harvest", StringComparison.OrdinalIgnoreCase)) {
            pool = "harvest";
        }

        if (pool is null) {
            return;
        }

        if (!_worldPools.TryGetValue(pool, out var list)) {
            list = [];
            _worldPools[pool] = list;
        }

        if (!list.Contains(id, StringComparer.OrdinalIgnoreCase)) {
            list.Add(id);
        }

        if (!_worldPools.TryGetValue("shot", out var fallback)) {
            fallback = [];
            _worldPools["shot"] = fallback;
        }

        if (!fallback.Contains(id, StringComparer.OrdinalIgnoreCase) && pool.StartsWith("shot_smallarms", StringComparison.OrdinalIgnoreCase)) {
            fallback.Add(id);
        }
    }

    private string ResolveWorldId(string kind) {
        var mapped = kind switch {
            "explode" => "explode",
            "sw_fire" => "sw_antimatter",
            "sw_explode" => "explode",
            "sw_overload" => "sw_overload",
            "sw_tempest_alarm" => "sw_tempest_alarm",
            "burn" => "explode",
            "claim" => "pickup",
            "container_drop" => "explode",
            "harvest" => "harvest",
            "deposit" => "deposit",
            "place" => "confirm",
            "repair" => "confirm",
            "sell" => "click",
            "pickup" => "pickup",
            "unit_ready" => "unit_ready",
            "construction_complete" => "construction_complete",
            "not_enough_resources" => "not_enough_resources",
            "training" => "training",
            _ => MapSwKind(kind)
        };
        if (_worldPools.TryGetValue(mapped, out var list) && list.Count > 0) {
            return list[_sfxRng.Next(list.Count)];
        }

        if (mapped.StartsWith("shot_", StringComparison.OrdinalIgnoreCase)
            && _worldPools.TryGetValue("shot", out var fallback)
            && fallback.Count > 0) {
            return fallback[_sfxRng.Next(fallback.Count)];
        }

        return mapped;
    }

    private static string MapSwKind(string kind) {
        if (kind.StartsWith("sw_fire_", StringComparison.Ordinal) || kind.StartsWith("sw_hit_", StringComparison.Ordinal)) {
            var tail = kind[(kind.LastIndexOf('_') + 1)..];
            return "sw_" + tail;
        }

        return kind;
    }

    public void PlayUiSfx(string id) => Sfx.PlayUi(id, AudioMixer.UiSfx(_mix));

    public void PlayBark(string id) => PlayAnnouncer(id);

    public void PlayAnnouncer(string id) {
        if (IsOrderAck(id) && !_barks.TryOrder(_mix.UnitBarkFrequency)) {
            return;
        }

        var volume = AudioMixer.Voice(_mix, AudioMixer.VoiceBase);
        _announcer?.Stop();
        _announcer?.Dispose();
        _announcer = Sfx.CreateOneShot(id, volume);
        if (_announcer is null) {
            Sfx.PlayUi(id, volume);
            return;
        }

        _announcer.Play();
    }

    /// <summary>
    ///     Repeatable EVA confirms (train / insufficient funds). Same lock as soldier
    ///     order barks — spam-clicking the sidebar does not stack a line per click.
    /// </summary>
    public static bool IsOrderAck(string kind) {
        return kind is "training" or "not_enough_resources";
    }

    public void PlayUnitBark(string defId, string action) {
        var select = string.Equals(action, "select", StringComparison.OrdinalIgnoreCase);
        if (select ? !_barks.TrySelect(_mix.UnitBarkFrequency) : !_barks.TryOrder(_mix.UnitBarkFrequency)) {
            return;
        }

        var id = UnitBarks.Next(defId, action);
        if (id is not null) {
            Sfx.PlayUi(id, AudioMixer.Voice(_mix));
        }
    }

    public void PlayUnitBarks(IReadOnlyList<WorldSoundSpot> spots, string action, int infantryCount) {
        if (spots.Count == 0) {
            return;
        }

        var select = string.Equals(action, "select", StringComparison.OrdinalIgnoreCase);
        if (select ? !_barks.TrySelect(_mix.UnitBarkFrequency) : !_barks.TryOrder(_mix.UnitBarkFrequency)) {
            return;
        }

        var voices = AudioMixer.ChorusVoices(select || IsOrder(action) ? infantryCount : 1);
        var volume = AudioMixer.Voice(_mix);
        EnqueueBark(spots[0], action, 0f, volume, 0f);
        if (voices < 2) {
            return;
        }

        for (var i = 1; i < voices; i++) {
            var spot = spots[Math.Min(i, spots.Count - 1)];
            var delay = 0.04f * i + (float)(_sfxRng.NextDouble() * 0.03);
            var pitch = (float)(_sfxRng.NextDouble() * 0.14 - 0.07);
            EnqueueBark(spot, action, delay, volume * 0.62f, pitch);
        }
    }

    private void EnqueueBark(WorldSoundSpot spot, string action, float delay, float volume, float pitch) {
        var id = UnitBarks.Next(spot.DefId, action);
        if (id is null) {
            return;
        }

        if (delay <= 0f) {
            PlayPositional(id, spot.WorldX, spot.WorldY, spot.Screen, volume, pitch);
            return;
        }

        _pendingBarks.Add(new PendingBark(id, delay, volume, pitch, spot.WorldX, spot.WorldY, spot.Screen));
    }

    private static bool IsOrder(string action) {
        return action is "move" or "attack" or "cheer";
    }

    private readonly record struct PendingBark(string Id, float Delay, float Volume, float Pitch, int WorldX, int WorldY, Vector2 Screen);
}
