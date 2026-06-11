namespace T1InvRec.Data.Prefs;

/// <summary>
///     Maps 0–100 Options sliders onto playback gain. Center (50) is unity so
///     default thumbs sit in the middle; 100 is 2× so the right half still boosts.
/// </summary>
public static class AudioMixer {
    public const int Center = 50;
    /// <summary>Old menu loop was 0.24; default play level is 50% louder.</summary>
    public const float MenuMusicBase = 0.24f * 1.5f;
    public const float MatchMusicBase = 0.36f;
    public const float UiSfxBase = 0.55f;
    public const float WorldSfxBase = 0.75f;
    public const float VoiceBase = 0.78f;

    public static float SliderGain(int percent) => Math.Clamp(percent, 0, 100) / (float)Center;

    public static float Bus(int master, int channel) =>
        Math.Clamp(SliderGain(master) * SliderGain(channel), 0f, 4f);

    public static float ClampPlay(float volume) => Math.Clamp(volume, 0f, 1f);

    public static float Music(UserPrefs prefs, bool menu) {
        var bed = menu ? MenuMusicBase : MatchMusicBase;
        return ClampPlay(bed * Bus(prefs.MasterVolume, prefs.MusicVolume) * SliderGain(prefs.AmbientVolume));
    }

    public static float UiSfx(UserPrefs prefs, float baseVolume = UiSfxBase) =>
        ClampPlay(baseVolume * Bus(prefs.MasterVolume, prefs.SfxVolume));

    public static float WorldSfx(UserPrefs prefs, float baseVolume) =>
        ClampPlay(baseVolume * Bus(prefs.MasterVolume, prefs.SfxVolume));

    public static float Voice(UserPrefs prefs, float baseVolume = VoiceBase) =>
        ClampPlay(baseVolume * Bus(prefs.MasterVolume, prefs.VoiceVolume));

    public static bool ShouldPlayBark(int frequency, Random rng) {
        var chance = SliderGain(frequency);
        if (chance <= 0f) {
            return false;
        }

        if (chance >= 1f) {
            return true;
        }

        return rng.NextDouble() < chance;
    }

    /// <summary>
    ///     Time between unit acknowledges. Frequency 50 is the classic ~2s order lock;
    ///     100 tightens toward 1s; 0 mutes. Rapid clicks never beat this floor.
    /// </summary>
    public static float AckGapSeconds(int frequency, float baseGap) {
        if (frequency <= 0) {
            return float.PositiveInfinity;
        }

        var gain = Math.Clamp(SliderGain(frequency), 0.35f, 1.75f);
        return Math.Max(0.55f, baseGap / gain);
    }

    /// <summary>Overlapping infantry confirms. One voice below 2; stacked mass at 2+; never more than 3.</summary>
    public static int ChorusVoices(int infantryCount) {
        if (infantryCount <= 1) {
            return 1;
        }

        return infantryCount < 8 ? Math.Min(infantryCount, 3) : 3;
    }
}
