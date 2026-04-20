using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using T1InvRec.Audio.SFX;

namespace T1InvRec.Audio;

/*
 * File: src/Audio/AudioManager.cs
 *
 * SFX, voice barks, and looping menu/skirmish music. World SFX are camera-aware.
 */

/// <summary>Central audio host for the vertical slice.</summary>
public sealed class AudioManager {
    public SfxPlayer Sfx { get; } = new();
    private SoundEffectInstance? _music;
    private string? _musicId;

    public void LoadFrom(string contentRoot) {
        void Add(string id, string rel) {
            var path = Path.Combine(contentRoot, rel);
            if (!File.Exists(path)) {
                return;
            }

            using var stream = new MemoryStream(File.ReadAllBytes(path));
            Sfx.Load(id, SoundEffect.FromStream(stream));
        }

        Add("click", Path.Combine("Audio", "SFX", "UI", "click.wav"));
        Add("confirm", Path.Combine("Audio", "SFX", "UI", "confirm.wav"));
        Add("shot", Path.Combine("Audio", "SFX", "Combat", "shot.wav"));
        Add("explode", Path.Combine("Audio", "SFX", "Combat", "explode.wav"));
        Add("harvest", Path.Combine("Audio", "SFX", "Vehicles", "harvest.wav"));
        Add("deposit", Path.Combine("Audio", "SFX", "Vehicles", "deposit.wav"));
        Add("menu", Path.Combine("Audio", "Music", "menu.wav"));
        Add("skirmish", Path.Combine("Audio", "Music", "skirmish.wav"));
        var voice = Path.Combine(contentRoot, "Audio", "Voice");
        if (Directory.Exists(voice)) {
            foreach (var file in Directory.GetFiles(voice, "*.wav", SearchOption.AllDirectories)) {
                var id = Path.GetFileNameWithoutExtension(file);
                using var stream = new MemoryStream(File.ReadAllBytes(file));
                Sfx.Load(id, SoundEffect.FromStream(stream));
            }
        }
    }

    public void PlayMusic(string id) {
        if (_musicId == id) {
            return;
        }

        _music?.Stop();
        _music?.Dispose();
        _music = Sfx.CreateLoop(id, id == "menu" ? 0.28f : 0.24f);
        _musicId = id;
        _music?.Play();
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

    public void PlayWorld(string kind, int worldX, int worldY, Vector2 screenPos, int viewportWidth, int viewportHeight, float zoom) {
        var id = kind switch {
            "shot" => "shot",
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
        if (id is "unit_ready" or "construction_complete" or "not_enough_resources" or "training" or "sir" or "yes_sir" or "acknowledged"
            or "battle_control_online" or "you_are_victorious" or "you_have_lost") {
            Sfx.PlayUi(id);
            return;
        }

        if (id == "harvest") {
            if (_harvestCooldown > 0f) {
                return;
            }

            _harvestCooldown = 0.28f;
        }

        if (screenPos.X < -64 || screenPos.Y < -64 || screenPos.X > viewportWidth + 64 || screenPos.Y > viewportHeight + 64) {
            return;
        }

        var worldTiles = new Vector3(worldX / 1024f, 0f, worldY / 1024f);
        Sfx.PlayPositional(id, worldTiles, screenPos, viewportWidth, viewportHeight, zoom);
    }

    public void PlayBark(string id) => Sfx.PlayUi(id);
}
