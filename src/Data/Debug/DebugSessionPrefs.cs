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
    public bool PanUnbound { get; set; }
    public bool FogOfWar { get; set; } = true;
    public bool HearEnemyBaseControl { get; set; }
    public int GameSpeedSetting { get; set; } = DebugTimeScale.Default;
    public int DayNightCycleSpeed { get; set; } = DebugTimeScale.Default;
    public float? FrozenTimeOfDay { get; set; }
    public int? FrozenHour { get; set; }
    public bool AutoSkirmish { get; set; }
    public int AutoSkirmishDifficulty { get; set; } = 2;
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
            PanUnbound = runtime.PanUnbound,
            FogOfWar = runtime.FogOfWar,
            HearEnemyBaseControl = runtime.HearEnemyBaseControl,
            GameSpeedSetting = runtime.GameSpeedSetting,
            DayNightCycleSpeed = runtime.DayNightCycleSpeed,
            FrozenTimeOfDay = runtime.FrozenTimeOfDay,
            FrozenHour = runtime.FrozenHour,
            AutoSkirmish = runtime.AutoSkirmish,
            AutoSkirmishDifficulty = runtime.AutoSkirmishDifficulty,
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
        runtime.PanUnbound = PanUnbound;
        runtime.FogOfWar = FogOfWar;
        runtime.HearEnemyBaseControl = HearEnemyBaseControl;
        runtime.GameSpeedSetting = Math.Clamp(GameSpeedSetting, DebugTimeScale.Min, DebugTimeScale.Max);
        runtime.DayNightCycleSpeed = Math.Clamp(DayNightCycleSpeed, DebugTimeScale.Min, DebugTimeScale.Max);
        if (FrozenTimeOfDay is { } time) {
            runtime.FrozenTimeOfDay = DebugDayClock.Wrap(time);
        } else if (FrozenHour is { } hour) {
            runtime.FrozenTimeOfDay = DebugDayClock.AtHour(hour);
        } else {
            runtime.FrozenTimeOfDay = null;
        }
        runtime.AutoSkirmish = AutoSkirmish;
        runtime.AutoSkirmishDifficulty = AiDifficultyCatalog.ClampLevel(AutoSkirmishDifficulty);
        runtime.AutoSkirmishCycleMaps = AutoSkirmishCycleMaps;
        runtime.AutoSkirmishMapId = AutoSkirmishMapId ?? "";
        runtime.AutoSkirmishCycleIndex = Math.Max(0, AutoSkirmishCycleIndex);
        runtime.AutoSkirmishCycleColorIndex = AutoSkirmishColors.Wrap(AutoSkirmishCycleColorIndex);
        runtime.SimSpeed = DebugTimeScale.Multiplier(runtime.GameSpeedSetting);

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
