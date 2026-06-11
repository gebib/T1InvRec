using T1InvRec.Data.Prefs;

namespace T1InvRec.Tests.Data;

public sealed class AudioMixerTests {
    [Fact]
    public void CenterSliders_AreUnityGain() {
        Assert.Equal(1f, AudioMixer.SliderGain(50));
        Assert.Equal(0f, AudioMixer.SliderGain(0));
        Assert.Equal(2f, AudioMixer.SliderGain(100));
        Assert.Equal(1f, AudioMixer.Bus(50, 50));
    }

    [Fact]
    public void MenuMusic_DefaultIsFiftyPercentLouderThanOldBed() {
        var prefs = new UserPrefs();
        Assert.Equal(50, prefs.MasterVolume);
        Assert.Equal(50, prefs.MusicVolume);
        Assert.Equal(0.24f * 1.5f, AudioMixer.MenuMusicBase, 3);
        Assert.Equal(AudioMixer.MenuMusicBase, AudioMixer.Music(prefs, menu: true), 3);
    }

    [Fact]
    public void Sliders_MuteAndBoostPlayback() {
        var mute = new UserPrefs { MasterVolume = 0, MusicVolume = 50, SfxVolume = 50 };
        Assert.Equal(0f, AudioMixer.Music(mute, menu: true));
        Assert.Equal(0f, AudioMixer.UiSfx(mute));

        var hot = new UserPrefs { MasterVolume = 100, MusicVolume = 100, AmbientVolume = 50 };
        Assert.True(AudioMixer.Music(hot, menu: true) > AudioMixer.Music(new UserPrefs(), menu: true));
        Assert.True(AudioMixer.UiSfx(new UserPrefs { MasterVolume = 100, SfxVolume = 100 }) > AudioMixer.UiSfx(new UserPrefs()));
    }

    [Fact]
    public void BarkFrequency_CenterAlwaysPlays() {
        var rng = new Random(1);
        Assert.False(AudioMixer.ShouldPlayBark(0, rng));
        Assert.True(AudioMixer.ShouldPlayBark(50, rng));
        Assert.True(AudioMixer.ShouldPlayBark(100, rng));
    }

    [Fact]
    public void AckGap_MutesAtZero_AndNeverDropsBelowAFloor() {
        Assert.True(float.IsPositiveInfinity(AudioMixer.AckGapSeconds(0, BarkGate.OrderGapSeconds)));
        Assert.Equal(BarkGate.OrderGapSeconds, AudioMixer.AckGapSeconds(50, BarkGate.OrderGapSeconds), 3);
        Assert.True(AudioMixer.AckGapSeconds(100, BarkGate.OrderGapSeconds) < BarkGate.OrderGapSeconds);
        Assert.True(AudioMixer.AckGapSeconds(100, BarkGate.OrderGapSeconds) >= 0.55f);
        Assert.True(AudioMixer.AckGapSeconds(25, BarkGate.OrderGapSeconds) > BarkGate.OrderGapSeconds);
    }

    [Fact]
    public void ChorusVoices_StacksInfantry_ButCapsAtThree() {
        Assert.Equal(1, AudioMixer.ChorusVoices(0));
        Assert.Equal(1, AudioMixer.ChorusVoices(1));
        Assert.Equal(2, AudioMixer.ChorusVoices(2));
        Assert.Equal(3, AudioMixer.ChorusVoices(5));
        Assert.Equal(3, AudioMixer.ChorusVoices(20));
    }

    [Fact]
    public void LegacyMaxSliders_MigrateToCenter() {
        var prefs = new UserPrefs {
            MasterVolume = 100,
            MusicVolume = 100,
            SfxVolume = 100,
            VoiceVolume = 100,
            AmbientVolume = 100,
            DynamicRangeCompression = 100,
            UnitBarkFrequency = 100
        };
        Assert.True(prefs.MigrateLegacyMaxAudioSliders());
        Assert.Equal(50, prefs.MasterVolume);
        Assert.Equal(50, prefs.MusicVolume);
        Assert.Equal(50, prefs.SfxVolume);
        Assert.False(prefs.MigrateLegacyMaxAudioSliders());
    }
}
