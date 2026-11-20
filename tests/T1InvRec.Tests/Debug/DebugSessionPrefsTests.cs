using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

[Collection("RtsProfilerStatic")]
public sealed class DebugSessionPrefsTests {
    [Fact]
    public void FromRuntime_ApplyTo_RoundTripsSessionFlags() {
        RtsProfiler.Reset();
        SimPerfCuts.Reset();
        try {
            var source = new DebugRuntimeState {
            ShowTileGrid = true,
            ShowCollisionBox = true,
            ShowDebugInfo = true,
            GameWindowX = 120,
            GameWindowY = 80,
            GameWindowW = 2560,
            GameWindowH = 1440,
            GameWindowMaximized = true,
            ShowHpDebug = true,
            TurnOffAi = true,
            TurnOffPathFinding = true,
            TurnOffCollision = true,
            TurnOffSpatialQueries = true,
            PanUnbound = true,
            FogOfWar = false,
            HearEnemyBaseControl = true,
            DisableCooldown = true,
            FrameCap = 60,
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
        source.AutoSkirmishCycleDifficulty = false;
        source.AutoSkirmishCyclePlayers = false;
        source.AutoSkirmishCycleColors = false;
        source.AutoSkirmishMapId = "Sk_1v1_hilo";
        source.AutoSkirmishCycleIndex = 3;
        source.AutoSkirmishCycleColorIndex = 5;
        source.HasStudioWindow = true;
        source.StudioX = 80;
        source.StudioY = 40;
        source.StudioW = 1000;
        source.StudioH = 700;
        source.StudioLogSplit = 0.35f;
        source.StudioTab = 1;
        source.StudioLeftWidth = 410f;
        source.StudioPlotHeight = 90f;
        source.StudioCutsShare = 0.4f;
        source.StudioTableShare = 0.3f;

        var dest = new DebugRuntimeState();
        DebugSessionPrefs.FromRuntime(source).ApplyTo(dest);

        Assert.True(dest.ShowTileGrid);
        Assert.True(dest.ShowCollisionBox);
        Assert.True(dest.ShowDebugInfo);
        Assert.Equal(120, dest.GameWindowX);
        Assert.Equal(80, dest.GameWindowY);
        Assert.Equal(2560, dest.GameWindowW);
        Assert.Equal(1440, dest.GameWindowH);
        Assert.False(dest.GameWindowMaximized);
        Assert.True(dest.ShowHpDebug);
        Assert.True(dest.TurnOffAi);
        Assert.True(dest.TurnOffPathFinding);
        Assert.True(dest.TurnOffCollision);
        Assert.True(dest.TurnOffSpatialQueries);
        Assert.True(dest.PanUnbound);
        Assert.False(dest.FogOfWar);
        Assert.True(dest.HearEnemyBaseControl);
        Assert.True(dest.DisableCooldown);
        Assert.Equal(60, dest.FrameCap);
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
        Assert.False(dest.AutoSkirmishCycleDifficulty);
        Assert.False(dest.AutoSkirmishCyclePlayers);
        Assert.False(dest.AutoSkirmishCycleColors);
        Assert.Equal("Sk_1v1_hilo", dest.AutoSkirmishMapId);
        Assert.Equal(3, dest.AutoSkirmishCycleIndex);
        Assert.Equal(5, dest.AutoSkirmishCycleColorIndex);
        Assert.True(dest.HasStudioWindow);
        Assert.Equal(80, dest.StudioX);
        Assert.Equal(40, dest.StudioY);
        Assert.Equal(1000, dest.StudioW);
        Assert.Equal(700, dest.StudioH);
        Assert.Equal(0.35f, dest.StudioLogSplit);
        Assert.Equal(1, dest.StudioTab);
        Assert.Equal(410f, dest.StudioLeftWidth);
        Assert.Equal(90f, dest.StudioPlotHeight);
        Assert.Equal(0.4f, dest.StudioCutsShare);
        Assert.Equal(0.3f, dest.StudioTableShare);
        } finally {
            RtsProfiler.Reset();
            SimPerfCuts.Reset();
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
            store.Prefs.GameWindowX = 40;
            store.Prefs.GameWindowW = 2560;
            store.Prefs.GameWindowH = 1440;
            store.Prefs.AutoSkirmish = true;
            store.Prefs.AutoSkirmishDifficulty = 0;
            store.Prefs.FogOfWar = false;
            store.Prefs.FreezeDay = true;
            store.Prefs.TimeOfDay = DebugDayClock.AtHourMinute(22, 15);
            store.Prefs.HasStudioWindow = true;
            store.Prefs.StudioX = 12;
            store.Prefs.StudioW = 900;
            store.Prefs.StudioH = 600;
            store.Prefs.StudioLogSplit = 0.4f;
            store.Prefs.StudioTab = 1;
            store.Prefs.StudioLeftWidth = 360f;
            store.Prefs.StudioPlotHeight = 80f;
            store.Prefs.StudioCutsShare = 0.42f;
            store.Prefs.StudioTableShare = 0.28f;
            store.Save();

            var loaded = DebugSessionPrefsStore.LoadOrCreate(temp);
            Assert.False(loaded.CreatedNew);
            Assert.True(loaded.Prefs.ShowTileGrid);
            Assert.True(loaded.Prefs.ShowCollisionBox);
            Assert.True(loaded.Prefs.ShowHpDebug);
            Assert.Equal(40, loaded.Prefs.GameWindowX);
            Assert.Equal(2560, loaded.Prefs.GameWindowW);
            Assert.Equal(1440, loaded.Prefs.GameWindowH);
            Assert.True(loaded.Prefs.AutoSkirmish);
            Assert.Equal(0, loaded.Prefs.AutoSkirmishDifficulty);
            Assert.False(loaded.Prefs.FogOfWar);
            Assert.True(loaded.Prefs.FreezeDay);
            Assert.Equal(DebugDayClock.AtHourMinute(22, 15), loaded.Prefs.TimeOfDay);
            Assert.True(loaded.Prefs.HasStudioWindow);
            Assert.Equal(12, loaded.Prefs.StudioX);
            Assert.Equal(900, loaded.Prefs.StudioW);
            Assert.Equal(600, loaded.Prefs.StudioH);
            Assert.Equal(0.4f, loaded.Prefs.StudioLogSplit);
            Assert.Equal(1, loaded.Prefs.StudioTab);
            Assert.Equal(360f, loaded.Prefs.StudioLeftWidth);
            Assert.Equal(80f, loaded.Prefs.StudioPlotHeight);
            Assert.Equal(0.42f, loaded.Prefs.StudioCutsShare);
            Assert.Equal(0.28f, loaded.Prefs.StudioTableShare);
            Assert.True(File.Exists(Path.Combine(temp, "config", "platform", "debug_prefs.json")));
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, true);
            }
        }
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
    public void ApplyTo_MissingLogSplit_DefaultsToCenter() {
        var dest = new DebugRuntimeState {
            StudioLogSplit = 0.2f,
            StudioTab = 1
        };
        new DebugSessionPrefs {
            StudioLogSplit = 0f,
            StudioTab = 99,
            StudioLeftWidth = 0f,
            StudioPlotHeight = 0f,
            StudioCutsShare = 0f,
            StudioTableShare = 0f
        }.ApplyTo(dest);
        Assert.Equal(0.5f, dest.StudioLogSplit);
        Assert.Equal(0, dest.StudioTab);
        Assert.Equal(392f, dest.StudioLeftWidth);
        Assert.Equal(64f, dest.StudioPlotHeight);
        Assert.Equal(0.38f, dest.StudioCutsShare);
        Assert.Equal(0.34f, dest.StudioTableShare);
    }

    [Fact]
    public void ApplyTo_ClampsUndersizeWindowToHd() {
        var dest = new DebugRuntimeState();
        new DebugSessionPrefs {
            GameWindowW = 800,
            GameWindowH = 600
        }.ApplyTo(dest);
        Assert.Equal(1920, dest.GameWindowW);
        Assert.Equal(1080, dest.GameWindowH);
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
