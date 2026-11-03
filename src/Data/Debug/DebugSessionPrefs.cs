using T1InvRec.Data.Layout;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Developer session flags set from the studio profiler. Separate from player
///     <c>user_prefs</c> so Options reset cannot wipe them.
/// </summary>
public sealed class DebugSessionPrefs {
    public bool ShowTileGrid { get; set; }
    public bool ShowCollisionBox { get; set; }
    public bool ShowDebugInfo { get; set; }
    public int GameWindowX { get; set; }
    public int GameWindowY { get; set; }
    public int GameWindowW { get; set; } = LetterboxMath.DesignWidth;
    public int GameWindowH { get; set; } = LetterboxMath.DesignHeight;
    public bool GameWindowMaximized { get; set; }
    public bool ShowHpDebug { get; set; }
    public bool TurnOffAi { get; set; }
    public bool TurnOffPathFinding { get; set; }
    public bool TurnOffCollision { get; set; }
    public bool TurnOffSpatialQueries { get; set; }
    public bool TurnOffCombat { get; set; }
    public bool TurnOffMovement { get; set; }
    public bool PanUnbound { get; set; }
    public bool FogOfWar { get; set; } = true;
    public bool HearEnemyBaseControl { get; set; }
    public bool DisableCooldown { get; set; }
    public int GameSpeedSetting { get; set; } = DebugTimeScale.Default;
    public int DayNightCycleSpeed { get; set; } = DebugTimeScale.Default;
    /// <summary>When true, the clock and lighting stay at <see cref="TimeOfDay"/> across matches.</summary>
    public bool FreezeDay { get; set; }
    /// <summary>Pinned clock 0–1. Used only while <see cref="FreezeDay"/> is true.</summary>
    public float TimeOfDay { get; set; } = 0.35f;
    public bool FreezeGame { get; set; }
    public bool AutoSkirmish { get; set; }
    public int AutoSkirmishDifficulty { get; set; } = 2;
    public int AutoSkirmishPlayerCount { get; set; } = 2;
    public bool AutoSkirmishCycleMaps { get; set; } = true;
    public string AutoSkirmishMapId { get; set; } = "";
    public int AutoSkirmishCycleIndex { get; set; }
    public int AutoSkirmishCycleColorIndex { get; set; }
    public bool HasStudioWindow { get; set; }
    public int StudioX { get; set; }
    public int StudioY { get; set; }
    public int StudioW { get; set; }
    public int StudioH { get; set; }

    public static DebugSessionPrefs FromRuntime(DebugRuntimeState runtime) {
        return new DebugSessionPrefs {
            ShowTileGrid = runtime.ShowTileGrid,
            ShowCollisionBox = runtime.ShowCollisionBox,
            ShowDebugInfo = runtime.ShowDebugInfo,
            GameWindowX = runtime.GameWindowX,
            GameWindowY = runtime.GameWindowY,
            GameWindowW = runtime.GameWindowW,
            GameWindowH = runtime.GameWindowH,
            GameWindowMaximized = runtime.GameWindowMaximized,
            ShowHpDebug = runtime.ShowHpDebug,
            TurnOffAi = runtime.TurnOffAi,
            TurnOffPathFinding = runtime.TurnOffPathFinding,
            TurnOffCollision = runtime.TurnOffCollision,
            TurnOffSpatialQueries = runtime.TurnOffSpatialQueries,
            TurnOffCombat = runtime.TurnOffCombat,
            TurnOffMovement = runtime.TurnOffMovement,
            PanUnbound = runtime.PanUnbound,
            FogOfWar = runtime.FogOfWar,
            HearEnemyBaseControl = runtime.HearEnemyBaseControl,
            DisableCooldown = runtime.DisableCooldown,
            GameSpeedSetting = runtime.GameSpeedSetting,
            DayNightCycleSpeed = runtime.DayNightCycleSpeed,
            FreezeDay = runtime.FreezeDay,
            TimeOfDay = runtime.TimeOfDay,
            FreezeGame = runtime.FreezeGame,
            AutoSkirmish = runtime.AutoSkirmish,
            AutoSkirmishDifficulty = runtime.AutoSkirmishDifficulty,
            AutoSkirmishPlayerCount = runtime.AutoSkirmishPlayerCount,
            AutoSkirmishCycleMaps = runtime.AutoSkirmishCycleMaps,
            AutoSkirmishMapId = runtime.AutoSkirmishMapId ?? "",
            AutoSkirmishCycleIndex = runtime.AutoSkirmishCycleIndex,
            AutoSkirmishCycleColorIndex = runtime.AutoSkirmishCycleColorIndex,
            HasStudioWindow = runtime.HasStudioWindow,
            StudioX = runtime.StudioX,
            StudioY = runtime.StudioY,
            StudioW = runtime.StudioW,
            StudioH = runtime.StudioH
        };
    }

    public void ApplyTo(DebugRuntimeState runtime) {
        runtime.ShowTileGrid = ShowTileGrid;
        runtime.ShowCollisionBox = ShowCollisionBox;
        runtime.ShowDebugInfo = ShowDebugInfo;
        var width = GameWindowW >= LetterboxMath.DesignWidth ? GameWindowW : LetterboxMath.DesignWidth;
        var height = GameWindowH >= LetterboxMath.DesignHeight ? GameWindowH : LetterboxMath.DesignHeight;
        runtime.GameWindow = new GameWindowPlacement(GameWindowX, GameWindowY, width, height, false);
        runtime.ShowHpDebug = ShowHpDebug;
        runtime.TurnOffAi = TurnOffAi;
        runtime.TurnOffPathFinding = TurnOffPathFinding;
        runtime.TurnOffCollision = TurnOffCollision;
        runtime.TurnOffSpatialQueries = TurnOffSpatialQueries;
        runtime.TurnOffCombat = TurnOffCombat;
        runtime.TurnOffMovement = TurnOffMovement;
        runtime.PanUnbound = PanUnbound;
        runtime.FogOfWar = FogOfWar;
        runtime.HearEnemyBaseControl = HearEnemyBaseControl;
        runtime.DisableCooldown = DisableCooldown;
        runtime.GameSpeedSetting = Math.Clamp(GameSpeedSetting, DebugTimeScale.Min, DebugTimeScale.Max);
        runtime.DayNightCycleSpeed = Math.Clamp(DayNightCycleSpeed, DebugTimeScale.Min, DebugTimeScale.Max);
        runtime.SimSpeed = DebugTimeScale.Multiplier(runtime.GameSpeedSetting);
        runtime.FreezeGame = FreezeGame;
        runtime.FreezeDay = FreezeDay;
        if (FreezeDay && float.IsFinite(TimeOfDay)) {
            runtime.TimeOfDay = DebugDayClock.Wrap(TimeOfDay);
        }

        runtime.AutoSkirmish = AutoSkirmish;
        runtime.AutoSkirmishDifficulty = AiDifficultyCatalog.ClampLevel(AutoSkirmishDifficulty);
        runtime.AutoSkirmishPlayerCount = AutoSkirmishLayout.ClampPlayers(
            AutoSkirmishPlayerCount == 0 ? AutoSkirmishLayout.MinPlayers : AutoSkirmishPlayerCount);
        runtime.AutoSkirmishCycleMaps = AutoSkirmishCycleMaps;
        runtime.AutoSkirmishMapId = AutoSkirmishMapId ?? "";
        runtime.AutoSkirmishCycleIndex = Math.Max(0, AutoSkirmishCycleIndex);
        runtime.AutoSkirmishCycleColorIndex = AutoSkirmishColors.Wrap(AutoSkirmishCycleColorIndex);
        runtime.HasStudioWindow = HasStudioWindow && StudioW > 0 && StudioH > 0;
        runtime.StudioX = StudioX;
        runtime.StudioY = StudioY;
        runtime.StudioW = StudioW;
        runtime.StudioH = StudioH;
    }
}
