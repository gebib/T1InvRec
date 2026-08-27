using T1InvRec.Data.Layout;
using T1InvRec.Data.Menus;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Developer session flags set from the debug terminal. Separate from player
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
    public int TransparencyPercent { get; set; }
    public string Background { get; set; } = DebugTerminalStyle.DefaultBackground.ToHex();
    public string Frame { get; set; } = DebugTerminalStyle.DefaultFrame.ToHex();
    public string Input { get; set; } = DebugTerminalStyle.DefaultInput.ToHex();
    public string Output { get; set; } = DebugTerminalStyle.DefaultOutput.ToHex();
    public string Error { get; set; } = DebugTerminalStyle.DefaultError.ToHex();
    public string Command { get; set; } = DebugTerminalStyle.DefaultCommand.ToHex();
    public int WindowWidth { get; set; } = DebugTerminalWindow.DefaultWidth;
    public int WindowHeight { get; set; } = DebugTerminalWindow.DefaultHeight;

    public static DebugSessionPrefs FromRuntime(DebugRuntimeState runtime) {
        var style = runtime.Style;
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
            TransparencyPercent = style.TransparencyPercent,
            Background = style.Background.ToHex(),
            Frame = style.Frame.ToHex(),
            Input = style.Input.ToHex(),
            Output = style.Output.ToHex(),
            Error = style.Error.ToHex(),
            Command = style.Command.ToHex(),
            WindowWidth = style.WindowWidth,
            WindowHeight = style.WindowHeight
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

        var style = runtime.Style;
        style.TransparencyPercent = Math.Clamp(TransparencyPercent, 0, 100);
        if (DebugRgb.TryParse(Background, out var background)) {
            style.Background = DebugTerminalStyle.UpgradeLegacy(
                background, DebugTerminalStyle.LegacyBackground, DebugTerminalStyle.DefaultBackground);
        }

        if (DebugRgb.TryParse(Frame, out var frame)) {
            style.Frame = DebugTerminalStyle.UpgradeLegacy(
                frame, DebugTerminalStyle.LegacyFrame, DebugTerminalStyle.DefaultFrame);
        }

        if (DebugRgb.TryParse(Input, out var input)) {
            style.Input = DebugTerminalStyle.UpgradeFactory(
                input,
                DebugTerminalStyle.LegacyInput,
                DebugTerminalStyle.DullInput,
                DebugTerminalStyle.DefaultInput);
        }

        if (DebugRgb.TryParse(Output, out var output)) {
            style.Output = DebugTerminalStyle.UpgradeFactory(
                output,
                DebugTerminalStyle.LegacyOutput,
                DebugTerminalStyle.DullOutput,
                DebugTerminalStyle.DefaultOutput);
        }

        if (DebugRgb.TryParse(Error, out var error)) {
            style.Error = DebugTerminalStyle.UpgradeFactory(
                error,
                DebugTerminalStyle.LegacyError,
                DebugTerminalStyle.DullError,
                DebugTerminalStyle.DefaultError);
        }

        if (DebugRgb.TryParse(Command, out var command)) {
            style.Command = DebugTerminalStyle.UpgradeFactory(
                command,
                DebugTerminalStyle.LegacyCommand,
                DebugTerminalStyle.DullCommand,
                DebugTerminalStyle.DefaultCommand);
        }

        style.WindowWidth = Math.Clamp(WindowWidth, DebugTerminalWindow.MinWidth, DebugTerminalWindow.MaxWidth);
        style.WindowHeight = Math.Clamp(WindowHeight, DebugTerminalWindow.MinHeight, DebugTerminalWindow.MaxHeight);
    }
}
