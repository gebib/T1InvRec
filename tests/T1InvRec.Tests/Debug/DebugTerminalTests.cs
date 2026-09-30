using T1InvRec.Data.Debug;
using T1InvRec.Data.Debug.Commands;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Debug;

[Collection("RtsProfilerStatic")]
public sealed class DebugTerminalTests {
    private static DebugTerminalSession CreateSession(bool inMatch = false) {
        var runtime = new DebugRuntimeState {
            Version = "T1InvRec 0.0.0-test",
            DataHash = "abc123",
            SimulationHash = "def456",
            InMatch = inMatch
        };
        return new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), runtime);
    }

    [Fact]
    public void Help_ListsBuiltinsAndModuleStubs() {
        var session = CreateSession();
        session.InsertText("help");
        session.Submit();
        var text = string.Join('\n', session.Scrollback.Select(line => line.Text));
        foreach (var name in new[] { "help", "clear", "quit", "exit", "version", "data_hash", "unlock_campaigns", "credits", "unlock_speedrun", "complete_mission", "reset_progress", "mp_intro", "set_rank", "hide_status", "show_keys", "goto", "god", "fog", "win", "speed", "game_speed", "day_night_speed", "time_of_day", "freeze_the_game", "ai", "net", "save", "render", "tile_grid", "collision_box", "debug_hud", "t1_profiler", "pan_unbound", "set_default_window_size", "audio", "hear_enemy", "term_alpha", "term_bg", "term_frame", "term_input", "term_output", "term_error", "term_command", "term_reset", "term_size", "start_skirmish", "auto_skirmish", "list_maps", "spawn_infantry", "spawn_vehicle", "max_unit_limit_10k", "give_fund", "disable_cooldown", "end_mission", "turn_off_ai", "turn_off_path_finding", "turn_off_collision", "turn_off_spatial_queries", "turn_off_combat", "turn_off_movement" }) {
            Assert.Contains(name, text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("term_size", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(DebugTerminalWindow.DefaultSizeUsage, text, StringComparison.Ordinal);
        Assert.Equal(1, session.Registry.Commands.Count(c =>
            c.Name.Equals("term_alpha", StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(session.Registry.Commands, c =>
            c.Name.Equals("set_terminal_transparancy", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(session.Registry.Commands, c =>
            c.Name.Equals("set_terminal_transparency", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(session.Scrollback, line => line is { Kind: DebugLogKind.Input, Text: "> help" });
        Assert.Contains(session.Scrollback, line => line.Text.Contains("Registered commands", StringComparison.Ordinal));
        var help = string.Join('\n', session.Scrollback.Select(line => line.Text));
        Assert.Contains("fog [isEnabled]", help, StringComparison.Ordinal);
        Assert.Contains("Turns fog of war on or off.", help, StringComparison.Ordinal);
        Assert.Contains("Closes the terminal, not the game.", help, StringComparison.Ordinal);
        Assert.Contains("[PLAYER]", help, StringComparison.Ordinal);
        Assert.Contains("[DEVELOPER]", help, StringComparison.Ordinal);
        Assert.Contains(DebugCommandLanes.PlayerBlurb, help, StringComparison.Ordinal);
        Assert.Contains(DebugCommandLanes.DeveloperBlurb, help, StringComparison.Ordinal);
        Assert.Contains("[DEBUG]", help, StringComparison.Ordinal);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Group && line.Text.Contains("[DEBUG]", StringComparison.Ordinal));
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Group && line.Text.Contains("[PLAYER]", StringComparison.Ordinal));
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Group && line.Text.Contains("[DEVELOPER]", StringComparison.Ordinal));
        Assert.Contains(DisableCooldownDebugCommands.Usage, help, StringComparison.Ordinal);
        Assert.Contains("start_skirmish", help, StringComparison.Ordinal);
        Assert.Contains("Starts a default local skirmish", help, StringComparison.Ordinal);
        Assert.Contains("auto_skirmish", help, StringComparison.Ordinal);
        Assert.Contains("auto_skirmish [isEnabled] [aiDifficultyLevel] [map] [numberOfTeams]", help, StringComparison.Ordinal);
        Assert.Contains("list_maps", help, StringComparison.Ordinal);
        Assert.Contains("spawn_infantry <intNumber>", help, StringComparison.Ordinal);
        Assert.Contains("spawn_vehicle <intNumber>", help, StringComparison.Ordinal);
        Assert.Contains(GiveFundDebugCommands.Usage, help, StringComparison.Ordinal);
        Assert.Contains("Does not change the clock.", help, StringComparison.Ordinal);
        Assert.Contains("clock and lighting run together", help, StringComparison.Ordinal);
        Assert.Contains(TimeDebugCommands.TimeOfDayUsage, help, StringComparison.Ordinal);
        Assert.Contains("12 or 12:00 jumps there and freezes both", help, StringComparison.Ordinal);
        Assert.Contains("true freezes at this moment", help, StringComparison.Ordinal);
        Assert.Contains("false resumes the day/night cycle", help, StringComparison.Ordinal);
        Assert.Contains("Remembered across matches until false", help, StringComparison.Ordinal);
        Assert.DoesNotContain("freeze_the_day", help, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void QuickySkirmish_RequestsDefaultMatchAndClosesTerminal() {
        var session = CreateSession();
        session.InsertText("start_skirmish");
        session.Submit();
        Assert.True(session.Runtime.QuickySkirmishRequested);
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("start_skirmish:", StringComparison.Ordinal));
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_TrueLaunchesDefaultSkirmishAndPersists() {
        var session = CreateSession();
        var persisted = 0;
        session.Runtime.PersistSession = () => persisted++;
        session.InsertText("auto_skirmish true");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.True(session.Runtime.QuickySkirmishRequested);
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.Equal(1, persisted);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("auto_skirmish: true", StringComparison.Ordinal));
    }

    [Fact]
    public void AutoSkirmishAlias_AlsoToggles() {
        var session = CreateSession();
        session.InsertText("auto_skirmis true");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        session.InsertText("auto_skirmis false");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_TrueInMatch_PersistsWithoutRelaunch() {
        var session = CreateSession(inMatch: true);
        session.InsertText("auto_skirmish true");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.False(session.Runtime.QuickySkirmishRequested);
        Assert.False(session.Runtime.CloseOverlayRequested);
    }

    [Fact]
    public void SpawnInfantry_RequiresMatchAndCount() {
        var menu = CreateSession();
        menu.InsertText("spawn_infantry 4");
        menu.Submit();
        Assert.Contains(menu.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));

        var match = CreateSession(inMatch: true);
        match.InsertText("spawn_infantry");
        match.Submit();
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: spawn_infantry", StringComparison.Ordinal));
        string? tab = null;
        var count = 0;
        match.Runtime.SpawnSidebarUnits = (t, n) => {
            tab = t;
            count = n;
            return "spawn: ok";
        };
        match.InsertText("spawn_infantry 6");
        match.Submit();
        Assert.Equal("infantry", tab);
        Assert.Equal(6, count);
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("spawn: ok", StringComparison.Ordinal));

        match.InsertText("spawn_infantry 10000");
        match.Submit();
        Assert.Equal(10000, count);

        match.InsertText("spawn_infantry 10001");
        match.Submit();
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("-10000..10000", StringComparison.Ordinal));

        match.InsertText("spawn_infantry -4");
        match.Submit();
        Assert.Equal(-4, count);
    }

    [Fact]
    public void MaxUnitLimit10k_DefaultsTrue_AndFalseLiftsSpawnRange() {
        UnitCaps.Reset();
        try {
            var match = CreateSession(inMatch: true);
            var count = 0;
            match.Runtime.SpawnSidebarUnits = (_, n) => {
                count = n;
                return "spawn: ok";
            };

            match.InsertText("max_unit_limit_10k");
            match.Submit();
            Assert.Contains(match.Scrollback, line =>
                line.Kind == DebugLogKind.Output && line.Text.Contains("max_unit_limit_10k: true", StringComparison.Ordinal));
            Assert.True(UnitCaps.EnforceHard);

            match.InsertText("max_unit_limit_10k false");
            match.Submit();
            Assert.False(UnitCaps.EnforceHard);

            match.InsertText("spawn_infantry 20000");
            match.Submit();
            Assert.Equal(20000, count);

            match.InsertText("max_unit_limit_10k true");
            match.Submit();
            Assert.True(UnitCaps.EnforceHard);
        } finally {
            UnitCaps.Reset();
        }
    }

    [Fact]
    public void SpawnVehicle_CallsHostWithVehiclesTab() {
        var session = CreateSession(inMatch: true);
        string? tab = null;
        session.Runtime.SpawnSidebarUnits = (t, n) => {
            tab = t;
            return "spawn: " + n;
        };
        session.InsertText("spawn_vehicle 3");
        session.Submit();
        Assert.Equal("vehicles", tab);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("spawn: 3", StringComparison.Ordinal));
    }

    [Fact]
    public void GiveFund_RequiresMatchAndDefaultsToLocal() {
        var menu = CreateSession();
        menu.InsertText("give_fund");
        menu.Submit();
        Assert.Contains(menu.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));

        var match = CreateSession(inMatch: true);
        var toAi = true;
        match.Runtime.GiveFund = ai => {
            toAi = ai;
            return "give_fund: ok";
        };
        match.InsertText("give_fund");
        match.Submit();
        Assert.False(toAi);
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("give_fund: ok", StringComparison.Ordinal));

        match.InsertText("give_fund true");
        match.Submit();
        Assert.True(toAi);

        match.InsertText("give_fund false");
        match.Submit();
        Assert.False(toAi);

        match.InsertText("give_fund 5000");
        match.Submit();
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: give_fund", StringComparison.Ordinal));
    }

    [Fact]
    public void GiveFund_NotWiredInMatch_Errors() {
        var session = CreateSession(inMatch: true);
        session.InsertText("give_fund");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("not wired", StringComparison.Ordinal));
    }

    [Fact]
    public void DisableCooldown_TogglesAndDefaultsFalse() {
        var session = CreateSession();
        Assert.False(session.Runtime.DisableCooldown);
        session.InsertText("disable_cooldown");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("disable_cooldown: false", StringComparison.Ordinal));

        session.InsertText("disable_cooldown true");
        session.Submit();
        Assert.True(session.Runtime.DisableCooldown);
        session.InsertText("disable_cooldown false");
        session.Submit();
        Assert.False(session.Runtime.DisableCooldown);

        session.InsertText("disable_cooldown nope");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: disable_cooldown", StringComparison.Ordinal));
    }

    [Fact]
    public void Help_SplitsPlayerAndDeveloperLanes() {
        var session = CreateSession();
        Assert.Equal(DebugCommandAudience.Player, session.Registry.Commands.First(c => c.Name == "help").Audience);
        Assert.Equal(DebugCommandAudience.Player, session.Registry.Commands.First(c => c.Name == "credits").Audience);
        Assert.Equal(DebugCommandAudience.Developer, session.Registry.Commands.First(c => c.Name == "disable_cooldown").Audience);
        Assert.Equal(DebugCommandAudience.Developer, session.Registry.Commands.First(c => c.Name == "give_fund").Audience);
        Assert.Equal(DebugCommandAudience.Developer, session.Registry.Commands.First(c => c.Name == "fog").Audience);
    }

    [Fact]
    public void AutoSkirmis_SetsDifficulty() {
        var session = CreateSession();
        session.InsertText("auto_skirmish true 7");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.Equal(7, session.Runtime.AutoSkirmishDifficulty);
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        session.InsertText("auto_skirmish false 0");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Equal(0, session.Runtime.AutoSkirmishDifficulty);
        session.InsertText("auto_skirmish");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("Cannon Fodder", StringComparison.Ordinal)
            && line.Text.Contains("color next", StringComparison.Ordinal));
    }

    [Fact]
    public void AutoSkirmis_EightIsTeamCount() {
        var session = CreateSession();
        session.InsertText("auto_skirmish true 8");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.Equal(8, session.Runtime.AutoSkirmishPlayerCount);
        Assert.Equal(2, session.Runtime.AutoSkirmishDifficulty);
        session.InsertText("auto_skirmish 3 6");
        session.Submit();
        Assert.Equal(3, session.Runtime.AutoSkirmishDifficulty);
        Assert.Equal(6, session.Runtime.AutoSkirmishPlayerCount);
    }

    [Fact]
    public void AutoSkirmis_RejectsBadDifficulty() {
        var session = CreateSession();
        session.InsertText("auto_skirmish true 9");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Equal(2, session.Runtime.AutoSkirmishDifficulty);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("0-7", StringComparison.Ordinal));
    }

    [Fact]
    public void AutoSkirmis_RejectsBadToggle() {
        var session = CreateSession();
        session.InsertText("auto_skirmish maybe");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("usage: auto_skirmish", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AutoSkirmis_AcceptsDifficultyAlone() {
        var session = CreateSession();
        session.InsertText("auto_skirmish 3");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Equal(3, session.Runtime.AutoSkirmishDifficulty);
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_CycleAndPinnedMap() {
        var session = CreateSession();
        session.InsertText("auto_skirmish cycle");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmishCycleMaps);
        session.InsertText("auto_skirmish Sk_1v1_hilo");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmishCycleMaps);
        Assert.Equal("Sk_1v1_hilo", session.Runtime.AutoSkirmishMapId);
        session.InsertText("auto_skirmish true 4 cycle");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.Equal(4, session.Runtime.AutoSkirmishDifficulty);
        Assert.True(session.Runtime.AutoSkirmishCycleMaps);
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
    }

    [Fact]
    public void ListMaps_PrintsNameSlotsAndSize() {
        var session = CreateSession();
        session.InsertText("list_maps");
        session.Submit();
        var text = string.Join('\n', session.Scrollback.Select(line => line.Text));
        Assert.Contains("list_maps:", text, StringComparison.Ordinal);
        Assert.Contains("players", text, StringComparison.Ordinal);
        Assert.Contains("Sk_1v1_hilo", text, StringComparison.Ordinal);
        Assert.Contains("1v1 Hilo Cove", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ActivateTileGrid_PersistsSession() {
        var session = CreateSession();
        var snaps = new List<DebugSessionPrefs>();
        session.Runtime.PersistSession = () => snaps.Add(DebugSessionPrefs.FromRuntime(session.Runtime));
        session.InsertText("tile_grid true");
        session.Submit();
        Assert.True(session.Runtime.ShowTileGrid);
        Assert.True(snaps[^1].ShowTileGrid);
        session.InsertText("hear_enemy true");
        session.Submit();
        Assert.True(snaps[^1].HearEnemyBaseControl);
        session.InsertText("fog true");
        session.Submit();
        Assert.True(snaps[^1].FogOfWar);
        session.InsertText("pan_unbound true");
        session.Submit();
        Assert.True(session.Runtime.PanUnbound);
        Assert.True(snaps[^1].PanUnbound);
        session.InsertText("show_collition_box true");
        session.Submit();
        Assert.True(session.Runtime.ShowCollisionBox);
        Assert.True(snaps[^1].ShowCollisionBox);
    }

    [Fact]
    public void QuickySkirmish_RejectsArguments() {
        var session = CreateSession();
        session.InsertText("start_skirmish extra");
        session.Submit();
        Assert.False(session.Runtime.QuickySkirmishRequested);
        Assert.False(session.Runtime.CloseOverlayRequested);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("usage: start_skirmish", StringComparison.Ordinal));
    }

    [Fact]
    public void UnknownCommand_PrintsError_DoesNotThrow() {
        var session = CreateSession();
        session.InsertText("not-a-real-command");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("unknown command: not-a-real-command", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(session.Scrollback, line => line.Kind == DebugLogKind.Input && line.Text.StartsWith("> ", StringComparison.Ordinal));
    }

    [Fact]
    public void Quit_RequestsOverlayClose_NotProcessExit() {
        var session = CreateSession();
        session.InsertText("quit");
        session.Submit();
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.True(session.Runtime.ConsumeCloseOverlay());
        Assert.False(session.Runtime.CloseOverlayRequested);
    }

    [Fact]
    public void Exit_IsQuitAlias() {
        var session = CreateSession();
        session.InsertText("exit");
        session.Submit();
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.True(session.Runtime.ConsumeCloseOverlay());
    }

    [Fact]
    public void WriteBanner_LeavesScrollbackEmpty() {
        var session = CreateSession();
        session.WriteBanner();
        Assert.Empty(session.Scrollback);
    }

    [Fact]
    public void Chrome_HasTitleAndControlHints() {
        Assert.Equal("T1InvRec", DebugTerminalChrome.Title);
        var rows = DebugTerminalChrome.Rows(InputLabels.English);
        Assert.Contains(rows, item => item.Keys.Contains("quit / exit", StringComparison.Ordinal));
        Assert.Contains(rows, item => item.Keys == "Tab");
        Assert.True(DebugTerminalChrome.IsTypedCommand("help"));
        Assert.True(DebugTerminalChrome.IsTypedCommand("clear"));
        Assert.True(DebugTerminalChrome.IsTypedCommand("quit / exit"));
        Assert.False(DebugTerminalChrome.IsTypedCommand("Tab"));
        Assert.True(DebugTerminalChrome.ControlRowCount >= 1);
    }

    [Fact]
    public void Transparency_100Percent_StaysSlightlyVisible() {
        var style = new DebugTerminalStyle();
        Assert.Equal(DebugTerminalStyle.OpaqueFillAlpha, style.FillAlpha);
        Assert.True(DebugTerminalStyle.TryParsePercent("50%", out var half));
        Assert.Equal(50, half);
        Assert.True(DebugTerminalStyle.TryParsePercent("100%", out var full));
        style.TransparencyPercent = full;
        Assert.Equal(DebugTerminalStyle.GhostFillAlpha, style.FillAlpha);
        Assert.True(style.FillAlpha > 0);
        Assert.True(style.CaptionAlpha > style.FillAlpha);
        Assert.True(DebugTerminalStyle.TryParsePercent("150", out var clamped));
        Assert.Equal(100, clamped);
        Assert.False(DebugTerminalStyle.TryParsePercent("nope", out _));
    }

    [Fact]
    public void SetTerminalTransparancy_UpdatesStyle_IncludingMisspellingAlias() {
        var session = CreateSession();
        session.InsertText("set_terminal_transparancy 50%");
        session.Submit();
        Assert.Equal(50, session.Runtime.Style.TransparencyPercent);
        session.InsertText("set_terminal_transparency 100%");
        session.Submit();
        Assert.Equal(100, session.Runtime.Style.TransparencyPercent);
        Assert.Equal(DebugTerminalStyle.GhostFillAlpha, session.Runtime.Style.FillAlpha);
    }

    [Fact]
    public void SetTerminalColors_ParseHexAndReset() {
        var session = CreateSession();
        session.InsertText("set_terminal_bg #102030");
        session.Submit();
        session.InsertText("set_terminal_frame 80 140 220");
        session.Submit();
        session.InsertText("set_terminal_input #fa0");
        session.Submit();
        Assert.Equal(new DebugRgb(0x10, 0x20, 0x30), session.Runtime.Style.Background);
        Assert.Equal(new DebugRgb(80, 140, 220), session.Runtime.Style.Frame);
        Assert.Equal(new DebugRgb(0xFF, 0xAA, 0x00), session.Runtime.Style.Input);
        session.InsertText("set_terminal_reset");
        session.Submit();
        Assert.Equal(DebugTerminalStyle.DefaultBackground, session.Runtime.Style.Background);
        Assert.Equal(0, session.Runtime.Style.TransparencyPercent);
        Assert.Equal(DebugTerminalWindow.DefaultWidth, session.Runtime.Style.WindowWidth);
        Assert.Equal(DebugTerminalWindow.DefaultHeight, session.Runtime.Style.WindowHeight);
    }

    [Fact]
    public void UpgradeLegacy_ReplacesOldFactoryColors_KeepsCustom() {
        Assert.Equal(
            DebugTerminalStyle.DefaultInput,
            DebugTerminalStyle.UpgradeLegacy(
                DebugTerminalStyle.LegacyInput,
                DebugTerminalStyle.LegacyInput,
                DebugTerminalStyle.DefaultInput));
        Assert.Equal(
            new DebugRgb(1, 2, 3),
            DebugTerminalStyle.UpgradeLegacy(
                new DebugRgb(1, 2, 3),
                DebugTerminalStyle.LegacyInput,
                DebugTerminalStyle.DefaultInput));
    }

    [Fact]
    public void SetTerminalWindowSizeXy_ParsesWxH() {
        var session = CreateSession();
        Assert.True(DebugTerminalWindow.TryParseSize("500x750", out var w, out var h));
        Assert.Equal((500, 750), (w, h));
        session.InsertText("set_terminal_window_sizexy 500x750");
        session.Submit();
        Assert.Equal(500, session.Runtime.Style.WindowWidth);
        Assert.Equal(750, session.Runtime.Style.WindowHeight);
        session.InsertText("set_terminal_window_sizexy 10x10");
        session.Submit();
        Assert.Equal(DebugTerminalWindow.MinWidth, session.Runtime.Style.WindowWidth);
        Assert.Equal(DebugTerminalWindow.MinHeight, session.Runtime.Style.WindowHeight);
        session.InsertText("set_terminal_reset");
        session.Submit();
        Assert.Equal(DebugTerminalWindow.DefaultWidth, session.Runtime.Style.WindowWidth);
        Assert.Equal(DebugTerminalWindow.DefaultHeight, session.Runtime.Style.WindowHeight);
    }

    [Fact]
    public void TerminalWindow_DefaultIsCentered_ClampAllowsLetterbox() {
        var (x, y, width, height) = DebugTerminalWindow.DefaultBounds();
        Assert.Equal((1920 - width) / 2, x);
        Assert.Equal(DebugTerminalWindow.PlateMargin, y);
        Assert.True(x > 0 && y > 0);
        Assert.True(x + width < 1920);
        Assert.True(y + height <= 1080);
        var (left, _) = DebugTerminalWindow.ClampOrigin(-4000, y, width, height, -320, 0, 2560, 1080);
        Assert.Equal(-320, left);
        var close = DebugTerminalWindow.CloseBounds(x, y, width);
        Assert.Equal(x + width - DebugTerminalWindow.CloseSize, close.X);
        Assert.Equal(DebugTerminalWindow.CaptionHeight, close.Height);
    }

    [Fact]
    public void InputWell_IsATightCenteredStrip() {
        Assert.Equal(4, DebugTerminalWindow.InputWellPad);
        Assert.Equal(26, DebugTerminalWindow.InputWellHeight(18, progress: false));
        Assert.Equal(44, DebugTerminalWindow.InputWellHeight(18, progress: true));
    }

    [Fact]
    public void VersionAndDataHash_PrintInjectedValues() {
        var session = CreateSession();
        session.InsertText("version");
        session.Submit();
        session.InsertText("data_hash");
        session.Submit();
        var text = string.Join('\n', session.Scrollback.Select(line => line.Text));
        Assert.Contains("T1InvRec 0.0.0-test", text);
        Assert.Contains("data_hash=abc123", text);
        Assert.Contains("simulation_hash=def456", text);
    }

    [Fact]
    public void UnlockCampaigns_TogglesAndPersists() {
        var session = CreateSession();
        var persisted = new List<bool>();
        session.Runtime.PersistUnlockCampaigns = persisted.Add;
        session.InsertText("unlock-campaigns on");
        session.Submit();
        Assert.True(session.Runtime.UnlockCampaigns);
        session.InsertText("unlock-campaigns off");
        session.Submit();
        Assert.False(session.Runtime.UnlockCampaigns);
        Assert.Equal(new[] { true, false }, persisted);
    }

    [Fact]
    public void ShowMk_DefaultsFalse_TogglesAndPersists() {
        var session = CreateSession();
        var persisted = new List<bool>();
        session.Runtime.PersistShowMenuKeys = persisted.Add;
        Assert.False(session.Runtime.ShowMenuKeys);
        session.InsertText("show_keys");
        session.Submit();
        Assert.Contains(session.Scrollback, line => line.Text.Contains("show_keys: false", StringComparison.Ordinal));
        session.InsertText("show_keys true");
        session.Submit();
        Assert.True(session.Runtime.ShowMenuKeys);
        session.InsertText("show_keys false");
        session.Submit();
        Assert.False(session.Runtime.ShowMenuKeys);
        Assert.Equal(new[] { true, false }, persisted);
    }

    [Fact]
    public void SetFog_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.FogOfWar);
        session.InsertText("fog true");
        session.Submit();
        Assert.True(session.Runtime.FogOfWar);
        session.InsertText("fog false");
        session.Submit();
        Assert.False(session.Runtime.FogOfWar);
        session.InsertText("fog maybe");
        session.Submit();
        Assert.False(session.Runtime.FogOfWar);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: fog", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SetGameSpeed_InMatch_ClampsRange() {
        var session = CreateSession(inMatch: true);
        session.InsertText("game_speed 8");
        session.Submit();
        Assert.Equal(8, session.Runtime.GameSpeedSetting);
        Assert.Equal(8f, session.Runtime.SimSpeed);
        session.InsertText("game_speed -10");
        session.Submit();
        Assert.Equal(-10, session.Runtime.GameSpeedSetting);
        Assert.Equal(1f / 12f, session.Runtime.SimSpeed, 3);
        session.InsertText("game_speed 21");
        session.Submit();
        Assert.Equal(-10, session.Runtime.GameSpeedSetting);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: game_speed", StringComparison.OrdinalIgnoreCase));
        session.InsertText("day_night_speed 3");
        session.Submit();
        Assert.Equal(3, session.Runtime.DayNightCycleSpeed);
        Assert.Equal(8f, DebugTimeScale.Multiplier(8));
        Assert.Equal(1f, DebugTimeScale.Multiplier(1));
        Assert.Equal(0.5f, DebugTimeScale.Multiplier(0));
    }

    [Fact]
    public void TimeOfDay_InMatch_TimeFreezesClock_TrueFalseHoldOrResume() {
        var session = CreateSession(inMatch: true);
        session.InsertText("time_of_day 22:15");
        session.Submit();
        Assert.Equal(DebugDayClock.AtHourMinute(22, 15), session.Runtime.JumpTimeOfDay);
        Assert.Equal("22:15", DebugDayClock.Format(session.Runtime.TimeOfDay));
        Assert.True(session.Runtime.FreezeDay);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("22:15  frozen", StringComparison.Ordinal));

        session.Runtime.JumpTimeOfDay = null;
        session.InsertText("time_of_day false");
        session.Submit();
        Assert.False(session.Runtime.FreezeDay);
        Assert.Null(session.Runtime.JumpTimeOfDay);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("22:15  running", StringComparison.Ordinal));

        session.InsertText("time_of_day true");
        session.Submit();
        Assert.True(session.Runtime.FreezeDay);
        Assert.Null(session.Runtime.JumpTimeOfDay);
        Assert.Equal("22:15", DebugDayClock.Format(session.Runtime.TimeOfDay));

        session.InsertText("time_of_day 0");
        session.Submit();
        Assert.True(session.Runtime.FreezeDay);
        Assert.Equal(DebugDayClock.AtHour(0), session.Runtime.JumpTimeOfDay);
        Assert.Equal("00:00", DebugDayClock.Format(session.Runtime.TimeOfDay));

        session.InsertText("time_of_day 25");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: time_of_day", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TimeOfDay_PersistsPinnedClock() {
        var session = CreateSession(inMatch: true);
        var snaps = new List<DebugSessionPrefs>();
        session.Runtime.PersistSession = () => snaps.Add(DebugSessionPrefs.FromRuntime(session.Runtime));
        session.InsertText("time_of_day 12");
        session.Submit();
        Assert.True(snaps[^1].FreezeDay);
        Assert.Equal(DebugDayClock.AtHour(12), snaps[^1].TimeOfDay);
        session.InsertText("time_of_day false");
        session.Submit();
        Assert.False(snaps[^1].FreezeDay);

        var restored = new DebugRuntimeState();
        snaps[0].ApplyTo(restored);
        Assert.True(restored.FreezeDay);
        Assert.Equal(DebugDayClock.AtHour(12), restored.TimeOfDay);
    }

    [Fact]
    public void TimeOfDay_NeedsMatch() {
        var session = CreateSession();
        session.InsertText("time_of_day 12");
        session.Submit();
        Assert.Null(session.Runtime.JumpTimeOfDay);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ActivateTileGrid_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.ShowTileGrid);
        session.InsertText("tile_grid true");
        session.Submit();
        Assert.True(session.Runtime.ShowTileGrid);
        session.InsertText("tile_grid false");
        session.Submit();
        Assert.False(session.Runtime.ShowTileGrid);
        session.InsertText("tile_grid maybe");
        session.Submit();
        Assert.False(session.Runtime.ShowTileGrid);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: tile_grid", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ShowCollitionBox_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.ShowCollisionBox);
        session.InsertText("show_collition_box true");
        session.Submit();
        Assert.True(session.Runtime.ShowCollisionBox);
        session.InsertText("show_collision_box false");
        session.Submit();
        Assert.False(session.Runtime.ShowCollisionBox);
        session.InsertText("show_collition_box maybe");
        session.Submit();
        Assert.False(session.Runtime.ShowCollisionBox);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: collision_box", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void PanUnbound_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.PanUnbound);
        session.InsertText("pan_unbound");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("pan_unbound: false", StringComparison.Ordinal));
        session.InsertText("pan_unbound true");
        session.Submit();
        Assert.True(session.Runtime.PanUnbound);
        session.InsertText("pan_unbound false");
        session.Submit();
        Assert.False(session.Runtime.PanUnbound);
        session.InsertText("pan_unbound maybe");
        session.Submit();
        Assert.False(session.Runtime.PanUnbound);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: pan_unbound", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SetDefaultWindowSize_ParsesPresetsAndCustom() {
        var session = CreateSession();
        Assert.Equal(1920, session.Runtime.GameWindowW);
        session.InsertText("set_default_window_size");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("set_default_window_size: 1920x1080 (hd)", StringComparison.Ordinal));
        session.InsertText("set_default_window_size 2k");
        session.Submit();
        Assert.Equal(2560, session.Runtime.GameWindowW);
        Assert.Equal(1440, session.Runtime.GameWindowH);
        session.InsertText("set_default_window_size hd");
        session.Submit();
        Assert.Equal(1920, session.Runtime.GameWindowW);
        Assert.Equal(1080, session.Runtime.GameWindowH);
        session.InsertText("set_default_window_size 2560x1440");
        session.Submit();
        Assert.Equal(2560, session.Runtime.GameWindowW);
        session.InsertText("set_default_window_size 800x600");
        session.Submit();
        Assert.Equal(2560, session.Runtime.GameWindowW);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: set_default_window_size", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ShowDebugInfo_TogglesAndPersists() {
        var session = CreateSession();
        var persisted = new List<bool>();
        session.Runtime.PersistShowDebugInfo = persisted.Add;
        Assert.False(session.Runtime.ShowDebugInfo);
        session.InsertText("debug_hud true");
        session.Submit();
        Assert.True(session.Runtime.ShowDebugInfo);
        session.InsertText("debug_hud false");
        session.Submit();
        Assert.False(session.Runtime.ShowDebugInfo);
        session.InsertText("debug_hud maybe");
        session.Submit();
        Assert.False(session.Runtime.ShowDebugInfo);
        Assert.Equal(new[] { true, false }, persisted);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: debug_hud", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void T1Profiler_TogglesProfilerAndPersists() {
        RtsProfiler.Reset();
        try {
            var session = CreateSession();
            Assert.False(session.Runtime.ShowHpDebug);
            session.InsertText("t1_profiler true");
            session.Submit();
            Assert.True(session.Runtime.ShowHpDebug);
            Assert.True(RtsProfiler.IsTrackingActive);
            session.InsertText("t1_profiler false");
            session.Submit();
            Assert.False(session.Runtime.ShowHpDebug);
            session.InsertText("hp_debug true");
            session.Submit();
            Assert.True(session.Runtime.ShowHpDebug);
            session.InsertText("t1_profiler maybe");
            session.Submit();
            Assert.True(session.Runtime.ShowHpDebug);
            Assert.Contains(session.Scrollback, line =>
                line.Kind == DebugLogKind.Error && line.Text.Contains("usage: t1_profiler", StringComparison.OrdinalIgnoreCase));
        } finally {
            RtsProfiler.Reset();
        }
    }

    [Fact]
    public void TurnOffCuts_ToggleAndPersist() {
        SimPerfCuts.Reset();
        try {
            var session = CreateSession();
            Assert.False(session.Runtime.TurnOffAi);
            session.InsertText("turn_off_ai true");
            session.Submit();
            Assert.True(session.Runtime.TurnOffAi);
            Assert.True(SimPerfCuts.TurnOffAi);
            session.InsertText("turn_off_path_finding true");
            session.Submit();
            session.InsertText("turn_off_collision true");
            session.Submit();
            session.InsertText("turn_off_spatial_queries true");
            session.Submit();
            Assert.True(session.Runtime.TurnOffPathFinding);
            Assert.True(session.Runtime.TurnOffCollision);
            Assert.True(session.Runtime.TurnOffSpatialQueries);
            session.InsertText("turn_off_ai false");
            session.Submit();
            Assert.False(session.Runtime.TurnOffAi);
            session.InsertText("turn_off_collision maybe");
            session.Submit();
            Assert.True(session.Runtime.TurnOffCollision);
            Assert.Contains(session.Scrollback, line =>
                line.Kind == DebugLogKind.Error
                && line.Text.Contains("usage: turn_off_collision", StringComparison.OrdinalIgnoreCase));
        } finally {
            SimPerfCuts.Reset();
        }
    }

    [Fact]
    public void HearEnemyBase_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.HearEnemyBaseControl);
        session.InsertText("hear_enemy true");
        session.Submit();
        Assert.True(session.Runtime.HearEnemyBaseControl);
        session.InsertText("hear_enemy false");
        session.Submit();
        Assert.False(session.Runtime.HearEnemyBaseControl);
    }

    [Fact]
    public void RemovedTimeCommands_AreUnknown() {
        var session = CreateSession(inMatch: true);
        foreach (var name in new[] { "freeze_the_day", "freeze_hour", "pause" }) {
            session.InsertText(name);
            session.Submit();
            Assert.Contains(session.Scrollback, line =>
                line.Kind == DebugLogKind.Error
                && line.Text.Contains("unknown command: " + name, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void FreezeTheGame_TogglesSimHold() {
        var menu = CreateSession();
        menu.InsertText("freeze_the_game true");
        menu.Submit();
        Assert.False(menu.Runtime.FreezeGame);
        Assert.Contains(menu.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));

        var session = CreateSession(inMatch: true);
        session.InsertText("freeze_the_game");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("freeze_the_game: false", StringComparison.Ordinal));
        session.InsertText("freeze_the_game true");
        session.Submit();
        Assert.True(session.Runtime.FreezeGame);
        session.InsertText("freeze_the_game false");
        session.Submit();
        Assert.False(session.Runtime.FreezeGame);
    }

    [Fact]
    public void SetFog_NoArgs_PrintsCurrent() {
        var session = CreateSession();
        session.InsertText("fog");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("fog: false", StringComparison.Ordinal));
        session.InsertText("fog true");
        session.Submit();
        session.InsertText("fog");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("fog: true", StringComparison.Ordinal));
    }

    [Fact]
    public void Clear_EmptiesScrollback() {
        var session = CreateSession();
        session.InsertText("help");
        session.Submit();
        Assert.NotEmpty(session.Scrollback);
        session.InsertText("clear");
        session.Submit();
        Assert.Empty(session.Scrollback);
    }

    [Fact]
    public void Credits_RequestsOpen_DoesNotNeedAMatch() {
        var session = CreateSession();
        session.InsertText("credits");
        session.Submit();
        Assert.True(session.Runtime.OpenCreditsRequested);
        Assert.True(session.Runtime.ConsumeOpenCredits());
        Assert.False(session.Runtime.OpenCreditsRequested);
    }

    [Fact]
    public void ApplyEdit_UsesFrozenTextMap() {
        var session = CreateSession();
        session.InsertText("hello world");
        session.ApplyEdit(TextEditAction.MoveWordLeft);
        Assert.Equal(6, session.Caret);
        session.ApplyEdit(TextEditAction.SelectAll);
        session.ApplyEdit(TextEditAction.Backspace);
        Assert.Equal("", session.InputLine);
    }

    [Fact]
    public void TabComplete_FillsBestCommandAndCycles() {
        var session = CreateSession();
        session.InsertText("he");
        Assert.Equal("lp", session.SuggestionSuffix);
        Assert.True(session.TabComplete());
        Assert.Equal("help ", session.InputLine);
        Assert.Equal(5, session.Caret);
        Assert.Equal("", session.SuggestionSuffix);
        Assert.True(session.TabComplete());
        Assert.EndsWith(" ", session.InputLine);
        Assert.DoesNotContain("  ", session.InputLine, StringComparison.Ordinal);
    }

    [Fact]
    public void Suggest_PrefixAndInfix_FillCanonicalCommandWithSpace() {
        var session = CreateSession();
        session.InsertText("auto");
        Assert.StartsWith("_skirmish", session.SuggestionSuffix, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(session.RemainingPlaceholders, p => p.Name == "isEnabled");
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("auto_skirmish ", session.InputLine);

        session.ApplyEdit(TextEditAction.SelectAll);
        session.ApplyEdit(TextEditAction.Backspace);
        session.InsertText("skirmi");
        Assert.Equal("auto_skirmish", session.SuggestionHint);
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("auto_skirmish ", session.InputLine);

        session.ApplyEdit(TextEditAction.SelectAll);
        session.ApplyEdit(TextEditAction.Backspace);
        session.InsertText("auto_skirmis");
        Assert.Equal("h", session.SuggestionSuffix);
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("auto_skirmish ", session.InputLine);
    }

    [Fact]
    public void Suggest_PrefersCanonicalName_OverAlias() {
        var session = CreateSession();
        session.InsertText("unlock_camp");
        Assert.StartsWith("aigns", session.SuggestionSuffix, StringComparison.OrdinalIgnoreCase);
        session.TabComplete();
        Assert.Equal("unlock_campaigns ", session.InputLine);
    }

    [Fact]
    public void AcceptSuggestion_AppendsGhostSuffix() {
        var session = CreateSession();
        session.InsertText("cle");
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("clear ", session.InputLine);
    }

    [Fact]
    public void Suggest_PartialInsideName_PicksBestCommand() {
        var session = CreateSession();
        session.InsertText("fo");
        Assert.Equal("g", session.SuggestionSuffix);
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("fog ", session.InputLine);

        session.ApplyEdit(TextEditAction.SelectAll);
        session.ApplyEdit(TextEditAction.Backspace);
        session.InsertText("grid");
        Assert.Equal("tile_grid", session.SuggestionHint);
        Assert.True(session.TabComplete());
        Assert.Equal("tile_grid ", session.InputLine);
    }

    [Fact]
    public void Suggest_SkippedLetters_StillFindsCommand() {
        var session = CreateSession();
        session.InsertText("hlp");
        Assert.Equal("help", session.Registry.Suggest("hlp"));
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("help ", session.InputLine);
    }

    [Fact]
    public void CompletionsFor_UnknownPrefix_IsEmpty() {
        var session = CreateSession();
        Assert.Empty(session.Registry.CompletionsFor("zzzz"));
        Assert.Null(session.Registry.Suggest("zzzz"));
    }

    [Fact]
    public void ThrownHandler_PrintsError() {
        var registry = new DebugCommandRegistry();
        CoreDebugCommands.Register(registry);
        registry.Register("boom", "boom", "Throws on purpose.", "Test", _ => throw new InvalidOperationException("nope"));
        var session = new DebugTerminalSession(registry, new DebugRuntimeState());
        session.InsertText("boom");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("error: nope", StringComparison.Ordinal));
    }

    [Fact]
    public void GroupPalette_DebugIsRedAndHighlightStaysSubtle() {
        Assert.True(DebugGroupPalette.TryParseHelpGroup("  [DEBUG]", out var group));
        Assert.Equal("DEBUG", group);
        var debug = DebugGroupPalette.Style("  [DEBUG]");
        Assert.True(debug.Ink.R >= 220);
        Assert.True(debug.Ink.R > debug.Ink.G + 80);
        Assert.True(debug.Ink.R > debug.Ink.B + 80);
        Assert.True(debug.FillAlpha <= 24);
        var developer = DebugGroupPalette.Style("  [DEVELOPER]");
        Assert.Equal(debug.Ink, developer.Ink);
        var player = DebugGroupPalette.Style("  [PLAYER]");
        Assert.NotEqual(debug.Ink, player.Ink);
        Assert.True(player.Ink.G > player.Ink.R);
        var core = DebugGroupPalette.Style("  [Core]");
        Assert.NotEqual(debug.Ink, core.Ink);
        Assert.True(core.FillAlpha <= 20);
        Assert.True(core.Fill.R + core.Fill.G + core.Fill.B < core.Ink.R + core.Ink.G + core.Ink.B);
        var time = DebugGroupPalette.Style("  [Time]");
        Assert.NotEqual(core.Ink, time.Ink);
    }
}
