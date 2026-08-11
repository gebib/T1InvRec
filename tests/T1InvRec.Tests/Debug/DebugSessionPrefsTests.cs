using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

[Collection("RtsProfilerStatic")]
public sealed class DebugSessionPrefsTests {
    [Fact]
    public void FromRuntime_ApplyTo_RoundTripsSessionFlags() {
        RtsProfiler.Reset();
        try {
            var source = new DebugRuntimeState {
            ShowTileGrid = true,
            ShowCollisionBox = true,
            ShowDebugInfo = true,
            RememberGameWindow = true,
            GameWindowX = 120,
            GameWindowY = 80,
            GameWindowW = 2560,
            GameWindowH = 1440,
            GameWindowMaximized = true,
            ShowHpDebug = true,
            PanUnbound = true,
            FogOfWar = false,
            HearEnemyBaseControl = true,
            DisableCooldown = true,
            GameSpeedSetting = 8,
            DayNightCycleSpeed = -2,
            FreezeDay = true,
            TimeOfDay = DebugDayClock.AtHour(12),
            FreezeGame = true,
            AutoSkirmish = true
        };
        source.AutoSkirmishDifficulty = 7;
        source.AutoSkirmishPlayerCount = 6;
        source.AutoSkirmishCycleMaps = false;
        source.AutoSkirmishMapId = "Sk_1v1_hilo";
        source.AutoSkirmishCycleIndex = 3;
        source.AutoSkirmishCycleColorIndex = 5;
        source.Style.TransparencyPercent = 40;
        source.Style.Background = new DebugRgb(1, 2, 3);
        source.Style.WindowWidth = 800;
        source.Style.WindowHeight = 600;

        var dest = new DebugRuntimeState();
        DebugSessionPrefs.FromRuntime(source).ApplyTo(dest);

        Assert.True(dest.ShowTileGrid);
        Assert.True(dest.ShowCollisionBox);
        Assert.True(dest.ShowDebugInfo);
        Assert.True(dest.RememberGameWindow);
        Assert.Equal(120, dest.GameWindowX);
        Assert.Equal(80, dest.GameWindowY);
        Assert.Equal(2560, dest.GameWindowW);
        Assert.Equal(1440, dest.GameWindowH);
        Assert.True(dest.GameWindowMaximized);
        Assert.True(dest.ShowHpDebug);
        Assert.True(dest.PanUnbound);
        Assert.False(dest.FogOfWar);
        Assert.True(dest.HearEnemyBaseControl);
        Assert.True(dest.DisableCooldown);
        Assert.Equal(8, dest.GameSpeedSetting);
        Assert.Equal(8f, dest.SimSpeed);
        Assert.Equal(-2, dest.DayNightCycleSpeed);
        Assert.True(dest.FreezeDay);
        Assert.Equal(DebugDayClock.AtHour(12), dest.TimeOfDay);
        Assert.True(dest.FreezeGame);
        Assert.True(dest.AutoSkirmish);
        Assert.Equal(7, dest.AutoSkirmishDifficulty);
        Assert.Equal(6, dest.AutoSkirmishPlayerCount);
        Assert.False(dest.AutoSkirmishCycleMaps);
        Assert.Equal("Sk_1v1_hilo", dest.AutoSkirmishMapId);
        Assert.Equal(3, dest.AutoSkirmishCycleIndex);
        Assert.Equal(5, dest.AutoSkirmishCycleColorIndex);
        Assert.Equal(40, dest.Style.TransparencyPercent);
        Assert.Equal(new DebugRgb(1, 2, 3), dest.Style.Background);
        Assert.Equal(800, dest.Style.WindowWidth);
        Assert.Equal(600, dest.Style.WindowHeight);
        } finally {
            RtsProfiler.Reset();
        }
    }

    [Fact]
    public void Store_SavesAndReloads() {
        var temp = Path.Combine(Path.GetTempPath(), "t1-debug-prefs-" + Guid.NewGuid().ToString("N"));
        try {
            var store = DebugSessionPrefsStore.LoadOrCreate(temp);
            Assert.True(store.CreatedNew);
            store.Prefs.ShowTileGrid = true;
            store.Prefs.ShowCollisionBox = true;
            store.Prefs.ShowHpDebug = true;
            store.Prefs.RememberGameWindow = true;
            store.Prefs.GameWindowX = 40;
            store.Prefs.GameWindowW = 2560;
            store.Prefs.GameWindowH = 1440;
            store.Prefs.AutoSkirmish = true;
            store.Prefs.AutoSkirmishDifficulty = 0;
            store.Prefs.FogOfWar = false;
            store.Prefs.FreezeDay = true;
            store.Prefs.TimeOfDay = DebugDayClock.AtHourMinute(22, 15);
            store.Prefs.Background = "#112233";
            store.Save();

            var loaded = DebugSessionPrefsStore.LoadOrCreate(temp);
            Assert.False(loaded.CreatedNew);
            Assert.True(loaded.Prefs.ShowTileGrid);
            Assert.True(loaded.Prefs.ShowCollisionBox);
            Assert.True(loaded.Prefs.ShowHpDebug);
            Assert.True(loaded.Prefs.RememberGameWindow);
            Assert.Equal(40, loaded.Prefs.GameWindowX);
            Assert.Equal(2560, loaded.Prefs.GameWindowW);
            Assert.Equal(1440, loaded.Prefs.GameWindowH);
            Assert.True(loaded.Prefs.AutoSkirmish);
            Assert.Equal(0, loaded.Prefs.AutoSkirmishDifficulty);
            Assert.False(loaded.Prefs.FogOfWar);
            Assert.True(loaded.Prefs.FreezeDay);
            Assert.Equal(DebugDayClock.AtHourMinute(22, 15), loaded.Prefs.TimeOfDay);
            Assert.Equal("#112233", loaded.Prefs.Background);
            Assert.True(File.Exists(Path.Combine(temp, "config", "platform", "debug_prefs.json")));
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, true);
            }
        }
    }

    [Fact]
    public void ApplyTo_UpgradesLegacyTerminalPalette() {
        var runtime = new DebugRuntimeState();
        var prefs = new DebugSessionPrefs {
            Background = DebugTerminalStyle.LegacyBackground.ToHex(),
            Input = DebugTerminalStyle.LegacyInput.ToHex(),
            Output = DebugTerminalStyle.LegacyOutput.ToHex(),
            Error = DebugTerminalStyle.LegacyError.ToHex(),
            Command = DebugTerminalStyle.LegacyCommand.ToHex()
        };
        prefs.ApplyTo(runtime);
        Assert.Equal(DebugTerminalStyle.DefaultBackground, runtime.Style.Background);
        Assert.Equal(DebugTerminalStyle.DefaultInput, runtime.Style.Input);
        Assert.Equal(DebugTerminalStyle.DefaultOutput, runtime.Style.Output);
        Assert.Equal(DebugTerminalStyle.DefaultError, runtime.Style.Error);
        Assert.Equal(DebugTerminalStyle.DefaultCommand, runtime.Style.Command);
    }

    [Fact]
    public void ApplyTo_UpgradesDullTerminalPalette() {
        var runtime = new DebugRuntimeState();
        var prefs = new DebugSessionPrefs {
            Input = DebugTerminalStyle.DullInput.ToHex(),
            Output = DebugTerminalStyle.DullOutput.ToHex(),
            Error = DebugTerminalStyle.DullError.ToHex(),
            Command = DebugTerminalStyle.DullCommand.ToHex()
        };
        prefs.ApplyTo(runtime);
        Assert.Equal(DebugTerminalStyle.DefaultInput, runtime.Style.Input);
        Assert.Equal(DebugTerminalStyle.DefaultOutput, runtime.Style.Output);
        Assert.Equal(DebugTerminalStyle.DefaultError, runtime.Style.Error);
        Assert.Equal(DebugTerminalStyle.DefaultCommand, runtime.Style.Command);
    }

    [Fact]
    public void UnknownCommand_DoesNotPersistSession() {
        var runtime = new DebugRuntimeState();
        var persisted = 0;
        runtime.PersistSession = () => persisted++;
        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), runtime);
        session.InsertText("not-a-real-command");
        session.Submit();
        Assert.Equal(0, persisted);
    }

    [Fact]
    public void ApplyTo_TurnsRememberWindowOnWhenNoSavedBox() {
        var dest = new DebugRuntimeState { RememberGameWindow = false };
        new DebugSessionPrefs { RememberGameWindow = false }.ApplyTo(dest);
        Assert.True(dest.RememberGameWindow);
    }

    [Fact]
    public void ApplyTo_KeepsRememberWindowOffWhenUserSavedABox() {
        var dest = new DebugRuntimeState();
        new DebugSessionPrefs {
            RememberGameWindow = false,
            GameWindowW = 2560,
            GameWindowH = 1440
        }.ApplyTo(dest);
        Assert.False(dest.RememberGameWindow);
        Assert.Equal(2560, dest.GameWindowW);
    }

    [Fact]
    public void ApplyTo_RunningClock_DoesNotPinTimeOfDay() {
        var dest = new DebugRuntimeState { TimeOfDay = 0.35f };
        new DebugSessionPrefs {
            FreezeDay = false,
            TimeOfDay = DebugDayClock.AtHour(12)
        }.ApplyTo(dest);
        Assert.False(dest.FreezeDay);
        Assert.Equal(0.35f, dest.TimeOfDay);
    }
}
