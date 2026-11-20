using T1InvRec.Data.Menus;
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
        Assert.True(prefs.VSync);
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
        source.ShowMenuKeys = true;
        source.ShowDebugInfo = true;
        var dest = new UserPrefs();
        dest.CopyFrom(source);
        Assert.True(dest.ShowMenuKeys);
        Assert.True(dest.ShowDebugInfo);
        Assert.Equal(120, dest.FrameCap);
        Assert.False(dest.IntegerScaling);
        Assert.Equal(QualityPresets.Ultra, dest.SpriteQuality);
        Assert.Equal(32, dest.MaxAudioChannels);
        Assert.Equal(40, dest.UnitBarkFrequency);
        dest.CopyFrom(new UserPrefs {
            DefaultGameSpeed = -2,
            SuperWeapons = 3,
            StartingCredits = 10000,
            StartingVehicles = 5,
            StartingInfantry = 10,
            DayNightHour = 10,
            DayNightCycle = false
        });
        Assert.Equal(-2, dest.DefaultGameSpeed);
        Assert.Equal(3, dest.SuperWeapons);
        Assert.Equal(10000, dest.StartingCredits);
        Assert.False(dest.DayNightCycle);
    }

    [Fact]
    public void DefaultPrefs_DayNightCycleOn() {
        Assert.True(new UserPrefs().DayNightCycle);
    }
}

public sealed class GameplayOptionsTests {
    [Fact]
    public void SpeedMultiplier_ZeroIsOneX() {
        Assert.Equal(1f, GameplayOptions.SpeedMultiplier(0));
        Assert.Equal(5f, GameplayOptions.SpeedMultiplier(5));
        Assert.Equal(0.2f, GameplayOptions.SpeedMultiplier(-5), 3);
        Assert.Equal(10, GameplayOptions.Speeds.Length);
        Assert.DoesNotContain(0, GameplayOptions.Speeds);
        Assert.Equal(1, GameplayOptions.Speeds[5]);
        Assert.Equal(1, GameplayOptions.ClampSpeed(0));
        Assert.Equal(1, GameplayOptions.ClampSpeed(1));
        Assert.Equal(-3, GameplayOptions.ClampSpeed(-3));
    }

    [Fact]
    public void ClampDayHour_HoursOnly_UnknownBecomesTen() {
        Assert.DoesNotContain(-1, GameplayOptions.DayHours);
        Assert.Equal(10, GameplayOptions.ClampDayHour(-1));
        Assert.Equal(10, GameplayOptions.ClampDayHour(99));
        Assert.Equal(0, GameplayOptions.ClampDayHour(0));
        Assert.Equal(22, GameplayOptions.ClampDayHour(22));
        Assert.Equal(10, GameplayOptions.ClampDayHour(10));
    }

    [Fact]
    public void ApplyLaunchPrefs_CopiesOptionsSpeedAndVictory() {
        var setup = MatchSetup.DefaultSkirmish();
        var prefs = new UserPrefs {
            DefaultGameSpeed = 3,
            WinCondition = nameof(VictoryCondition.DestroyHq)
        };
        GameplayOptions.ApplyLaunchPrefs(setup, prefs);
        Assert.Equal(3f, setup.GameSpeed);
        Assert.Equal(VictoryCondition.DestroyHq, setup.Victory);
    }

    [Fact]
    public void ParseVictory_UnknownIsAnnihilation() {
        Assert.Equal(VictoryCondition.Annihilation, GameplayOptions.ParseVictory(null));
        Assert.Equal(VictoryCondition.Annihilation, GameplayOptions.ParseVictory("nope"));
        Assert.Equal(VictoryCondition.CaptureHq, GameplayOptions.ParseVictory("capturehq"));
    }
}
