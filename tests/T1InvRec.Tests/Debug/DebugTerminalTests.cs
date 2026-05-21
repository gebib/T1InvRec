using T1InvRec.Data.Debug;
using T1InvRec.Data.Debug.Commands;
using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Debug;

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
        foreach (var name in new[] { "help", "clear", "quit", "exit", "version", "datahash", "unlock_cam", "credits", "unlock_sr", "complete_m", "reset_prog", "mp_first", "set_rank", "hide_svc", "show_mk", "goto", "god", "set_fog", "win", "speed", "set_game_speed", "set_day_night_cycle_speed", "freeze_time_at", "ai", "net", "save", "render", "activate_tile_grid", "show_collition_box", "show_debug_info", "pan_unbound", "audio", "hear_enemy_base", "set_terminal_transparancy", "set_terminal_bg", "set_terminal_frame", "set_terminal_input", "set_terminal_output", "set_terminal_error", "set_terminal_command", "set_terminal_reset", "set_terminal_window_sizexy", "quicky_skirmish", "auto_skirmis", "list_maps", "spawn_infantry", "spawn_vehicle" }) {
            Assert.Contains(name, text, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("set_terminal_window_sizexy", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(DebugTerminalWindow.DefaultSizeUsage, text, StringComparison.Ordinal);
        Assert.Equal(1, session.Registry.Commands.Count(c =>
            c.Name.Equals("set_terminal_transparancy", StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(session.Registry.Commands, c =>
            c.Name.Equals("set_terminal_transparency", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(session.Scrollback, line => line is { Kind: DebugLogKind.Input, Text: "> help" });
        Assert.Contains(session.Scrollback, line => line.Text.Contains("Registered commands", StringComparison.Ordinal));
        var help = string.Join('\n', session.Scrollback.Select(line => line.Text));
        Assert.Contains("set_fog [true|false]", help, StringComparison.Ordinal);
        Assert.Contains("Turns fog of war on or off.", help, StringComparison.Ordinal);
        Assert.Contains("Closes the terminal, not the game.", help, StringComparison.Ordinal);
        Assert.Contains("[DEBUG]", help, StringComparison.Ordinal);
        Assert.Contains("quicky_skirmish", help, StringComparison.Ordinal);
        Assert.Contains("Starts a default local skirmish", help, StringComparison.Ordinal);
        Assert.Contains("auto_skirmis", help, StringComparison.Ordinal);
        Assert.Contains("auto_skirmis [true|false] [0-7] [cycle|<map>]", help, StringComparison.Ordinal);
        Assert.Contains("list_maps", help, StringComparison.Ordinal);
        Assert.Contains("spawn_infantry <n>", help, StringComparison.Ordinal);
        Assert.Contains("spawn_vehicle <n>", help, StringComparison.Ordinal);
    }

    [Fact]
    public void QuickySkirmish_RequestsDefaultMatchAndClosesTerminal() {
        var session = CreateSession();
        session.InsertText("quicky_skirmish");
        session.Submit();
        Assert.True(session.Runtime.QuickySkirmishRequested);
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("quicky_skirmish:", StringComparison.Ordinal));
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_TrueLaunchesDefaultSkirmishAndPersists() {
        var session = CreateSession();
        var persisted = 0;
        session.Runtime.PersistSession = () => persisted++;
        session.InsertText("auto_skirmis true");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.True(session.Runtime.QuickySkirmishRequested);
        Assert.True(session.Runtime.CloseOverlayRequested);
        Assert.Equal(1, persisted);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("auto_skirmis: true", StringComparison.Ordinal));
    }

    [Fact]
    public void AutoSkirmishAlias_AlsoToggles() {
        var session = CreateSession();
        session.InsertText("auto_skirmish true");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        session.InsertText("auto_skirmish false");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_TrueInMatch_PersistsWithoutRelaunch() {
        var session = CreateSession(inMatch: true);
        session.InsertText("auto_skirmis true");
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

        match.InsertText("spawn_infantry 60000");
        match.Submit();
        Assert.Equal(60000, count);

        match.InsertText("spawn_infantry 60001");
        match.Submit();
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("0..60000", StringComparison.Ordinal));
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
    public void AutoSkirmis_SetsDifficulty() {
        var session = CreateSession();
        session.InsertText("auto_skirmis true 7");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmish);
        Assert.Equal(7, session.Runtime.AutoSkirmishDifficulty);
        Assert.True(session.Runtime.ConsumeQuickySkirmish());
        session.InsertText("auto_skirmis false 0");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Equal(0, session.Runtime.AutoSkirmishDifficulty);
        session.InsertText("auto_skirmis");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output
            && line.Text.Contains("Cannon Fodder", StringComparison.Ordinal)
            && line.Text.Contains("color next", StringComparison.Ordinal));
    }

    [Fact]
    public void AutoSkirmis_RejectsBadDifficulty() {
        var session = CreateSession();
        session.InsertText("auto_skirmis true 8");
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
        session.InsertText("auto_skirmis maybe");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("usage: auto_skirmis", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AutoSkirmis_AcceptsDifficultyAlone() {
        var session = CreateSession();
        session.InsertText("auto_skirmis 3");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmish);
        Assert.Equal(3, session.Runtime.AutoSkirmishDifficulty);
        Assert.False(session.Runtime.QuickySkirmishRequested);
    }

    [Fact]
    public void AutoSkirmis_CycleAndPinnedMap() {
        var session = CreateSession();
        session.InsertText("auto_skirmis cycle");
        session.Submit();
        Assert.True(session.Runtime.AutoSkirmishCycleMaps);
        session.InsertText("auto_skirmis Sk_1v1_hilo");
        session.Submit();
        Assert.False(session.Runtime.AutoSkirmishCycleMaps);
        Assert.Equal("Sk_1v1_hilo", session.Runtime.AutoSkirmishMapId);
        session.InsertText("auto_skirmis true 4 cycle");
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
        session.InsertText("activate_tile_grid true");
        session.Submit();
        Assert.True(session.Runtime.ShowTileGrid);
        Assert.True(snaps[^1].ShowTileGrid);
        session.InsertText("hear_enemy_base true");
        session.Submit();
        Assert.True(snaps[^1].HearEnemyBaseControl);
        session.InsertText("set_fog true");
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
        session.InsertText("quicky_skirmish extra");
        session.Submit();
        Assert.False(session.Runtime.QuickySkirmishRequested);
        Assert.False(session.Runtime.CloseOverlayRequested);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error
            && line.Text.Contains("usage: quicky_skirmish", StringComparison.Ordinal));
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
    public void VersionAndDataHash_PrintInjectedValues() {
        var session = CreateSession();
        session.InsertText("version");
        session.Submit();
        session.InsertText("datahash");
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
        session.InsertText("show_mk");
        session.Submit();
        Assert.Contains(session.Scrollback, line => line.Text.Contains("show_mk: false", StringComparison.Ordinal));
        session.InsertText("show_mk true");
        session.Submit();
        Assert.True(session.Runtime.ShowMenuKeys);
        session.InsertText("show_mk false");
        session.Submit();
        Assert.False(session.Runtime.ShowMenuKeys);
        Assert.Equal(new[] { true, false }, persisted);
    }

    [Fact]
    public void SetFog_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.FogOfWar);
        session.InsertText("set_fog true");
        session.Submit();
        Assert.True(session.Runtime.FogOfWar);
        session.InsertText("set_fog false");
        session.Submit();
        Assert.False(session.Runtime.FogOfWar);
        session.InsertText("set_fog maybe");
        session.Submit();
        Assert.False(session.Runtime.FogOfWar);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: set_fog", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SetGameSpeed_InMatch_ClampsRange() {
        var session = CreateSession(inMatch: true);
        session.InsertText("set_game_speed 8");
        session.Submit();
        Assert.Equal(8, session.Runtime.GameSpeedSetting);
        Assert.Equal(8f, session.Runtime.SimSpeed);
        session.InsertText("set_game_speed -10");
        session.Submit();
        Assert.Equal(-10, session.Runtime.GameSpeedSetting);
        Assert.Equal(1f / 12f, session.Runtime.SimSpeed, 3);
        session.InsertText("set_game_speed 21");
        session.Submit();
        Assert.Equal(-10, session.Runtime.GameSpeedSetting);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: set_game_speed", StringComparison.OrdinalIgnoreCase));
        session.InsertText("set_day_night_cycle_speed 3");
        session.Submit();
        Assert.Equal(3, session.Runtime.DayNightCycleSpeed);
        Assert.Equal(8f, DebugTimeScale.Multiplier(8));
        Assert.Equal(1f, DebugTimeScale.Multiplier(1));
        Assert.Equal(0.5f, DebugTimeScale.Multiplier(0));
    }

    [Fact]
    public void ActivateTileGrid_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.ShowTileGrid);
        session.InsertText("activate_tile_grid true");
        session.Submit();
        Assert.True(session.Runtime.ShowTileGrid);
        session.InsertText("activate_tile_grid false");
        session.Submit();
        Assert.False(session.Runtime.ShowTileGrid);
        session.InsertText("activate_tile_grid maybe");
        session.Submit();
        Assert.False(session.Runtime.ShowTileGrid);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: activate_tile_grid", StringComparison.OrdinalIgnoreCase));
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
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: show_collition_box", StringComparison.OrdinalIgnoreCase));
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
    public void ShowDebugInfo_TogglesAndPersists() {
        var session = CreateSession();
        var persisted = new List<bool>();
        session.Runtime.PersistShowDebugInfo = persisted.Add;
        Assert.False(session.Runtime.ShowDebugInfo);
        session.InsertText("show_debug_info true");
        session.Submit();
        Assert.True(session.Runtime.ShowDebugInfo);
        session.InsertText("show_debug_info false");
        session.Submit();
        Assert.False(session.Runtime.ShowDebugInfo);
        session.InsertText("show_debug_info maybe");
        session.Submit();
        Assert.False(session.Runtime.ShowDebugInfo);
        Assert.Equal(new[] { true, false }, persisted);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: show_debug_info", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void HearEnemyBase_TogglesFlag() {
        var session = CreateSession();
        Assert.False(session.Runtime.HearEnemyBaseControl);
        session.InsertText("hear_enemy_base true");
        session.Submit();
        Assert.True(session.Runtime.HearEnemyBaseControl);
        session.InsertText("hear_enemy_base false");
        session.Submit();
        Assert.False(session.Runtime.HearEnemyBaseControl);
    }

    [Fact]
    public void FreezeTimeAt_InMatch_LocksHour() {
        var session = CreateSession(inMatch: true);
        session.InsertText("freeze_time_at 18");
        session.Submit();
        Assert.Equal(18, session.Runtime.FrozenHour);
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("18:00", StringComparison.Ordinal));
        session.InsertText("freeze_time_at 7:30");
        session.Submit();
        Assert.Equal(7, session.Runtime.FrozenHour);
    }

    [Fact]
    public void FreezeTimeAt_RejectsBadHour_AndNeedsMatch() {
        var menu = CreateSession();
        menu.InsertText("freeze_time_at 12");
        menu.Submit();
        Assert.Null(menu.Runtime.FrozenHour);
        Assert.Contains(menu.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));

        var match = CreateSession(inMatch: true);
        match.InsertText("freeze_time_at 24");
        match.Submit();
        Assert.Null(match.Runtime.FrozenHour);
        Assert.Contains(match.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("usage: freeze_time_at", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SetFog_NoArgs_PrintsCurrent() {
        var session = CreateSession();
        session.InsertText("set_fog");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("set_fog: false", StringComparison.Ordinal));
        session.InsertText("set_fog true");
        session.Submit();
        session.InsertText("set_fog");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind != DebugLogKind.Error && line.Text.Contains("set_fog: true", StringComparison.Ordinal));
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
    public void Suggest_PrefersCanonicalName_OverAlias() {
        var session = CreateSession();
        session.InsertText("unlock_c");
        Assert.StartsWith("am", session.SuggestionSuffix, StringComparison.OrdinalIgnoreCase);
        session.TabComplete();
        Assert.Equal("unlock_cam ", session.InputLine);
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
        session.InsertText("fog");
        Assert.Equal("set_fog", session.SuggestionHint);
        Assert.Equal("", session.SuggestionSuffix);
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("set_fog ", session.InputLine);

        session.ApplyEdit(TextEditAction.SelectAll);
        session.ApplyEdit(TextEditAction.Backspace);
        session.InsertText("grid");
        Assert.Equal("activate_tile_grid", session.SuggestionHint);
        Assert.True(session.TabComplete());
        Assert.Equal("activate_tile_grid ", session.InputLine);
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
}
