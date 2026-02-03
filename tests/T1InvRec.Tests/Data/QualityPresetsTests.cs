using T1InvRec.Data.Prefs;

namespace T1InvRec.Tests.Data;

public sealed class QualityPresetsTests {
    [Fact]
    public void DefaultPrefs_MatchUltraHighestBundles() {
        var prefs = new UserPrefs();
        Assert.Equal(QualityPresets.UltraHighest, QualityPresets.MatchGraphics(prefs));
        Assert.Equal(QualityPresets.UltraHighest, QualityPresets.MatchAudio(prefs));
    }

    [Fact]
    public void ApplyGraphics_Low_ThenMatch() {
        var prefs = new UserPrefs();
        QualityPresets.ApplyGraphics(prefs, QualityPresets.Low);
        Assert.Equal(30, prefs.FrameCap);
        Assert.Equal(QualityPresets.Off, prefs.ShadowQuality);
        Assert.Equal(QualityPresets.Low, QualityPresets.MatchGraphics(prefs));
    }

    [Fact]
    public void TweakingAKnob_BecomesCustom() {
        var prefs = new UserPrefs();
        prefs.SpriteQuality = QualityPresets.Low;
        Assert.Equal(QualityPresets.Custom, QualityPresets.MatchGraphics(prefs));
    }

    [Fact]
    public void CopyFrom_KeepsNewGeneralFields() {
        var source = new UserPrefs {
            FrameCap = 120,
            IntegerScaling = false,
            SpriteQuality = QualityPresets.Ultra,
            MaxAudioChannels = 32,
            UnitBarkFrequency = 40
        };
        var dest = new UserPrefs();
        dest.CopyFrom(source);
        Assert.Equal(120, dest.FrameCap);
        Assert.False(dest.IntegerScaling);
        Assert.Equal(QualityPresets.Ultra, dest.SpriteQuality);
        Assert.Equal(32, dest.MaxAudioChannels);
        Assert.Equal(40, dest.UnitBarkFrequency);
    }
}
