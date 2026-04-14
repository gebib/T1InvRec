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
        foreach (var name in new[] { "help", "clear", "quit", "exit", "version", "datahash", "unlock_cam", "credits", "unlock_sr", "complete_m", "reset_prog", "mp_first", "set_rank", "hide_svc", "show_mk", "goto", "god", "fog", "win", "speed", "ai", "net", "save", "render", "audio", "set_terminal_transparancy", "set_terminal_bg", "set_terminal_frame", "set_terminal_input", "set_terminal_output", "set_terminal_error", "set_terminal_command", "set_terminal_reset", "set_terminal_window_sizexy" }) {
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
    public void Fog_OnMenu_SaysNeedsAMatch() {
        var session = CreateSession();
        session.InsertText("fog reveal");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("needs a match", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Fog_InMatch_SaysNotImplementedYet() {
        var session = CreateSession(inMatch: true);
        session.InsertText("fog reveal");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("not implemented yet", StringComparison.OrdinalIgnoreCase));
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
        Assert.Equal("help", session.InputLine);
        Assert.Equal(4, session.Caret);
        Assert.Equal("", session.SuggestionSuffix);
    }

    [Fact]
    public void Suggest_PrefersCanonicalName_OverAlias() {
        var session = CreateSession();
        session.InsertText("unlock_c");
        Assert.StartsWith("am", session.SuggestionSuffix, StringComparison.OrdinalIgnoreCase);
        session.TabComplete();
        Assert.Equal("unlock_cam", session.InputLine);
    }

    [Fact]
    public void AcceptSuggestion_AppendsGhostSuffix() {
        var session = CreateSession();
        session.InsertText("cle");
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("clear", session.InputLine);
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
        registry.Register("boom", "boom", "Test", _ => throw new InvalidOperationException("nope"));
        var session = new DebugTerminalSession(registry, new DebugRuntimeState());
        session.InsertText("boom");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Error && line.Text.Contains("error: nope", StringComparison.Ordinal));
    }
}
