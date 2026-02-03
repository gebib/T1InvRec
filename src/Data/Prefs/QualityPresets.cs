namespace T1InvRec.Data.Prefs;

/// <summary>
///     Named overall-quality bundles for the Settings GENERAL tab.
///     Individual knobs stay independent; the preset label becomes Custom when they no longer match a bundle.
/// </summary>
public static class QualityPresets {
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
    public const string Ultra = "Ultra";
    public const string UltraHighest = "UltraHighest";
    public const string Custom = "Custom";
    public const string Off = "Off";
    public const string Severe = "Severe";

    public static readonly string[] Overall = [Low, Medium, High, Ultra, UltraHighest];
    public static readonly string[] Sprite = [Low, Medium, High, Ultra];
    public static readonly string[] Lights = [Off, Low, Medium, High, Severe];
    public static readonly string[] Shadows = [Off, Low, Medium, High, Ultra];
    public static readonly string[] Gi = [Off, Low, Medium, High, Ultra];
    public static readonly int[] FrameCaps = [30, 60, 120, 144, 0];
    public static readonly int[] Channels = [8, 10, 16, 32, 64];

    public static int IndexOf(IReadOnlyList<string> tokens, string value, int fallback = 0) {
        for (var i = 0; i < tokens.Count; i++) {
            if (string.Equals(tokens[i], value, StringComparison.OrdinalIgnoreCase)) {
                return i;
            }
        }

        return fallback;
    }

    public static int IndexOf(int[] values, int value, int fallback = 0) {
        var i = Array.IndexOf(values, value);
        return i < 0 ? fallback : i;
    }

    public static void ApplyGraphics(UserPrefs prefs, string preset) {
        FillGraphics(prefs, preset);
        prefs.GraphicsQuality = preset;
    }

    public static void ApplyAudio(UserPrefs prefs, string preset) {
        FillAudio(prefs, preset);
        prefs.AudioQuality = preset;
    }

    public static string MatchGraphics(UserPrefs prefs) {
        foreach (var name in Overall) {
            var probe = new UserPrefs();
            FillGraphics(probe, name);
            if (SameGraphicsKnobs(prefs, probe)) {
                return name;
            }
        }

        return Custom;
    }

    public static string MatchAudio(UserPrefs prefs) {
        foreach (var name in Overall) {
            var probe = new UserPrefs();
            FillAudio(probe, name);
            if (SameAudioKnobs(prefs, probe)) {
                return name;
            }
        }

        return Custom;
    }

    private static void FillGraphics(UserPrefs prefs, string preset) {
        switch (preset) {
            case Low:
                prefs.VSync = true;
                prefs.FrameCap = 30;
                prefs.IntegerScaling = true;
                prefs.SpriteQuality = Low;
                prefs.DynamicLightLimit = Off;
                prefs.ShadowQuality = Off;
                prefs.GlobalIllumination = Off;
                break;
            case Medium:
                prefs.VSync = true;
                prefs.FrameCap = 60;
                prefs.IntegerScaling = true;
                prefs.SpriteQuality = Medium;
                prefs.DynamicLightLimit = Low;
                prefs.ShadowQuality = Medium;
                prefs.GlobalIllumination = Low;
                break;
            case High:
                prefs.VSync = true;
                prefs.FrameCap = 60;
                prefs.IntegerScaling = true;
                prefs.SpriteQuality = High;
                prefs.DynamicLightLimit = Medium;
                prefs.ShadowQuality = High;
                prefs.GlobalIllumination = Medium;
                break;
            case Ultra:
                prefs.VSync = true;
                prefs.FrameCap = 120;
                prefs.IntegerScaling = true;
                prefs.SpriteQuality = Ultra;
                prefs.DynamicLightLimit = High;
                prefs.ShadowQuality = Ultra;
                prefs.GlobalIllumination = Ultra;
                break;
            default:
                prefs.VSync = true;
                prefs.FrameCap = 60;
                prefs.IntegerScaling = true;
                prefs.SpriteQuality = High;
                prefs.DynamicLightLimit = Severe;
                prefs.ShadowQuality = High;
                prefs.GlobalIllumination = High;
                break;
        }
    }

    private static void FillAudio(UserPrefs prefs, string preset) {
        switch (preset) {
            case Low:
                SetVolumes(prefs, 60, 50, 50, 40, 40);
                prefs.MaxAudioChannels = 8;
                prefs.DynamicRangeCompression = 70;
                prefs.UnitBarkFrequency = 40;
                break;
            case Medium:
                SetVolumes(prefs, 80, 70, 70, 60, 60);
                prefs.MaxAudioChannels = 16;
                prefs.DynamicRangeCompression = 80;
                prefs.UnitBarkFrequency = 70;
                break;
            case High:
                SetVolumes(prefs, 100, 90, 90, 80, 80);
                prefs.MaxAudioChannels = 16;
                prefs.DynamicRangeCompression = 90;
                prefs.UnitBarkFrequency = 90;
                break;
            case Ultra:
                SetVolumes(prefs, 100, 100, 100, 90, 90);
                prefs.MaxAudioChannels = 32;
                prefs.DynamicRangeCompression = 100;
                prefs.UnitBarkFrequency = 100;
                break;
            default:
                SetVolumes(prefs, 100, 100, 100, 100, 100);
                prefs.MaxAudioChannels = 10;
                prefs.DynamicRangeCompression = 100;
                prefs.UnitBarkFrequency = 100;
                break;
        }
    }

    private static bool SameGraphicsKnobs(UserPrefs a, UserPrefs b) {
        return a.VSync == b.VSync
               && a.FrameCap == b.FrameCap
               && a.IntegerScaling == b.IntegerScaling
               && Same(a.SpriteQuality, b.SpriteQuality)
               && Same(a.DynamicLightLimit, b.DynamicLightLimit)
               && Same(a.ShadowQuality, b.ShadowQuality)
               && Same(a.GlobalIllumination, b.GlobalIllumination);
    }

    private static bool SameAudioKnobs(UserPrefs a, UserPrefs b) {
        return a.MasterVolume == b.MasterVolume
               && a.SfxVolume == b.SfxVolume
               && a.VoiceVolume == b.VoiceVolume
               && a.MusicVolume == b.MusicVolume
               && a.AmbientVolume == b.AmbientVolume
               && a.MaxAudioChannels == b.MaxAudioChannels
               && a.DynamicRangeCompression == b.DynamicRangeCompression
               && a.UnitBarkFrequency == b.UnitBarkFrequency;
    }

    private static void SetVolumes(UserPrefs prefs, int master, int sfx, int voice, int music, int ambient) {
        prefs.MasterVolume = master;
        prefs.SfxVolume = sfx;
        prefs.VoiceVolume = voice;
        prefs.MusicVolume = music;
        prefs.AmbientVolume = ambient;
    }

    private static bool Same(string left, string right) {
        return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }
}
