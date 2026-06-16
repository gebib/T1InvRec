using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class DebugSessionPrefsTests {
    [Fact]
    public void FromRuntime_ApplyTo_RoundTripsSessionFlags() {
        var source = new DebugRuntimeState {
            ShowTileGrid = true,
            ShowCollisionBox = true,
            ShowDebugInfo = true,
            PanUnbound = true,
            FogOfWar = false,
            HearEnemyBaseControl = true,
            GameSpeedSetting = 8,
            DayNightCycleSpeed = -2,
            FrozenHour = 18,
            AutoSkirmish = true
        };
        source.AutoSkirmishDifficulty = 7;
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
        Assert.True(dest.PanUnbound);
        Assert.False(dest.FogOfWar);
        Assert.True(dest.HearEnemyBaseControl);
        Assert.Equal(8, dest.GameSpeedSetting);
        Assert.Equal(8f, dest.SimSpeed);
        Assert.Equal(-2, dest.DayNightCycleSpeed);
        Assert.Equal(18, dest.FrozenHour);
        Assert.Equal(DebugDayClock.AtHour(18), dest.FrozenTimeOfDay);
        Assert.True(dest.AutoSkirmish);
        Assert.Equal(7, dest.AutoSkirmishDifficulty);
        Assert.False(dest.AutoSkirmishCycleMaps);
        Assert.Equal("Sk_1v1_hilo", dest.AutoSkirmishMapId);
        Assert.Equal(3, dest.AutoSkirmishCycleIndex);
        Assert.Equal(5, dest.AutoSkirmishCycleColorIndex);
        Assert.Equal(40, dest.Style.TransparencyPercent);
        Assert.Equal(new DebugRgb(1, 2, 3), dest.Style.Background);
        Assert.Equal(800, dest.Style.WindowWidth);
        Assert.Equal(600, dest.Style.WindowHeight);
    }

    [Fact]
    public void Store_SavesAndReloads() {
        var temp = Path.Combine(Path.GetTempPath(), "t1-debug-prefs-" + Guid.NewGuid().ToString("N"));
        try {
            var store = DebugSessionPrefsStore.LoadOrCreate(temp);
            Assert.True(store.CreatedNew);
            store.Prefs.ShowTileGrid = true;
            store.Prefs.ShowCollisionBox = true;
            store.Prefs.AutoSkirmish = true;
            store.Prefs.AutoSkirmishDifficulty = 0;
            store.Prefs.FogOfWar = false;
            store.Prefs.Background = "#112233";
            store.Save();

            var loaded = DebugSessionPrefsStore.LoadOrCreate(temp);
            Assert.False(loaded.CreatedNew);
            Assert.True(loaded.Prefs.ShowTileGrid);
            Assert.True(loaded.Prefs.ShowCollisionBox);
            Assert.True(loaded.Prefs.AutoSkirmish);
            Assert.Equal(0, loaded.Prefs.AutoSkirmishDifficulty);
            Assert.False(loaded.Prefs.FogOfWar);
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
    public void ApplyTo_LegacyFrozenHour_LocksClock() {
        var runtime = new DebugRuntimeState();
        var prefs = new DebugSessionPrefs { FrozenHour = 7 };
        prefs.ApplyTo(runtime);
        Assert.Equal(7, runtime.FrozenHour);
        Assert.Equal(DebugDayClock.AtHour(7), runtime.FrozenTimeOfDay);
    }

    [Fact]
    public void ApplyTo_FrozenTimeOfDay_KeepsMinutes() {
        var source = new DebugRuntimeState {
            FrozenTimeOfDay = DebugDayClock.AtHourMinute(7, 30)
        };
        var dest = new DebugRuntimeState();
        DebugSessionPrefs.FromRuntime(source).ApplyTo(dest);
        Assert.Equal(7 * 60 + 30, DebugDayClock.MinutesOf(dest.FrozenTimeOfDay!.Value));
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
}
