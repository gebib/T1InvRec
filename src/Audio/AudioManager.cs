using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using T1InvRec.Audio.SFX;
using T1InvRec.Audio.Voice;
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
    private string? _musicId;
    private UserPrefs _mix = new();
    private readonly Dictionary<string, List<string>> _worldPools = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _sfxRng = new();

    public void ApplyPrefs(UserPrefs prefs) {
        _mix.CopyFrom(prefs);
        ApplyMusicVolume();
    }

    public void LoadFrom(string contentRoot) {
        void Add(string id, params string[] rels) {
            foreach (var rel in rels) {
                var path = Path.Combine(contentRoot, rel);
                if (!File.Exists(path)) {
                    continue;
                }

                using var stream = new MemoryStream(File.ReadAllBytes(path));
                Sfx.Load(id, SoundEffect.FromStream(stream));
                RegisterWorldClip(id);
                return;
            }
        }

        Add("click", Path.Combine("_disposable", "audio", "ui_click_disposable.wav"));
        Add("ui_hover", Path.Combine("_disposable", "audio", "ui_hover_disposable.wav"));
        Add("confirm", Path.Combine("_disposable", "audio", "ui_confirm_disposable.wav"));
        Add("explode", Path.Combine("_disposable", "audio", "explode_disposable.wav"));
        Add("harvest", Path.Combine("_disposable", "audio", "harvest_disposable.wav"));
        Add("deposit", Path.Combine("_disposable", "audio", "deposit_disposable.wav"));
        Add("menu", Path.Combine("_disposable", "audio", "menu_disposable.wav"));
        Add("skirmish", Path.Combine("_disposable", "audio", "match_disposable.wav"));

        var audioDir = Path.Combine(contentRoot, "_disposable", "audio");
        if (Directory.Exists(audioDir)) {
            foreach (var file in Directory.GetFiles(audioDir, "shot*_disposable.wav")) {
                var stem = Path.GetFileNameWithoutExtension(file);
                var id = stem.EndsWith("_disposable", StringComparison.OrdinalIgnoreCase)
                    ? stem[..^"_disposable".Length]
                    : stem;
                using var stream = new MemoryStream(File.ReadAllBytes(file));
                Sfx.Load(id, SoundEffect.FromStream(stream));
                RegisterWorldClip(id);
            }
        }
        var voice = Path.Combine(contentRoot, "Audio", "Voice");
        if (Directory.Exists(voice)) {
            foreach (var file in Directory.GetFiles(voice, "*.wav", SearchOption.AllDirectories)) {
                var id = Path.GetFileNameWithoutExtension(file);
                using var stream = new MemoryStream(File.ReadAllBytes(file));
                Sfx.Load(id, SoundEffect.FromStream(stream));
            }
        }

        var unitVoice = Path.Combine(contentRoot, "_disposable", "audio", "voice");
        if (Directory.Exists(unitVoice)) {
            foreach (var file in Directory.GetFiles(unitVoice, "*.wav", SearchOption.AllDirectories)) {
                var id = Path.GetFileNameWithoutExtension(file);
                using var stream = new MemoryStream(File.ReadAllBytes(file));
                Sfx.Load(id, SoundEffect.FromStream(stream));
                var parts = id.Split('.');
                if (parts.Length >= 3) {
                    UnitBarks.Add(parts[0], parts[1], id);
                }
            }
        }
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

    private float _harvestCooldown;

    public void UpdateListener(int lookWorldX, int lookWorldY, float zoom) {
        var z = Math.Clamp(zoom, 0.35f, 2.2f);
        var height = Math.Clamp(6f / z, 2.5f, 18f);
        var pos = new Vector3(lookWorldX / 1024f, height, lookWorldY / 1024f);
        var forward = Vector3.Normalize(new Vector3(0f, -1f, 0.35f));
        Sfx.SetListener(pos, forward, Vector3.Up);
        if (_harvestCooldown > 0f) {
            _harvestCooldown -= 1f / 60f;
        }
    }

    public static bool IsBaseControl(string kind) {
        return kind is "unit_ready" or "construction_complete" or "not_enough_resources" or "training"
            or "place" or "repair" or "sell";
    }

    public void PlayWorld(string kind, int worldX, int worldY, Vector2 screenPos, int viewportWidth, int viewportHeight, float zoom) {
        var id = ResolveWorldId(kind);
        if (id is "unit_ready" or "construction_complete" or "not_enough_resources" or "training" or "sir" or "yes_sir" or "acknowledged"
            or "battle_control_online" or "you_are_victorious" or "you_have_lost") {
            Sfx.PlayUi(id, AudioMixer.Voice(_mix, AudioMixer.UiSfxBase));
            return;
        }

        if (id == "harvest") {
            if (_harvestCooldown > 0f) {
                return;
            }

            _harvestCooldown = 0.38f;
        }

        if (screenPos.X < -64 || screenPos.Y < -64 || screenPos.X > viewportWidth + 64 || screenPos.Y > viewportHeight + 64) {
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
                    ? (float)(_sfxRng.NextDouble() * 0.12 - 0.06)
                    : 0f;
        var volume = AudioMixer.WorldSfx(
            _mix,
            kind.StartsWith("shot_cannon", StringComparison.OrdinalIgnoreCase) ? 0.92f : AudioMixer.WorldSfxBase);
        Sfx.PlayPositional(id, worldTiles, screenPos, viewportWidth, viewportHeight, zoom, volume, pitch);
    }

    private void RegisterWorldClip(string id) {
        if (!id.StartsWith("shot", StringComparison.OrdinalIgnoreCase)) {
            return;
        }

        var pool = id;
        var cut = id.LastIndexOf('_');
        if (cut > 4 && int.TryParse(id[(cut + 1)..], out _)) {
            pool = id[..cut];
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
            "harvest" => "harvest",
            "deposit" => "deposit",
            "place" => "confirm",
            "repair" => "confirm",
            "sell" => "click",
            "unit_ready" => "unit_ready",
            "construction_complete" => "construction_complete",
            "not_enough_resources" => "not_enough_resources",
            "training" => "training",
            _ => kind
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

    public void PlayUiSfx(string id) => Sfx.PlayUi(id, AudioMixer.UiSfx(_mix));

    public void PlayBark(string id) => Sfx.PlayUi(id, AudioMixer.Voice(_mix, AudioMixer.UiSfxBase));

    public void PlayUnitBark(string defId, string action) {
        if (!AudioMixer.ShouldPlayBark(_mix.UnitBarkFrequency, _sfxRng)) {
            return;
        }

        var id = UnitBarks.Next(defId, action);
        if (id is not null) {
            Sfx.PlayUi(id, AudioMixer.Voice(_mix));
        }
    }
}
