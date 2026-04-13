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
        foreach (var name in new[] { "help", "clear", "quit", "exit", "version", "datahash", "unlock_cam", "credits", "unlock_sr", "complete_m", "reset_prog", "mp_first", "set_rank", "hide_svc", "goto", "god", "fog", "win", "speed", "ai", "net", "save", "render", "audio" }) {
            Assert.Contains(name, text, StringComparison.OrdinalIgnoreCase);
        }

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
    public void Chrome_HasDcseWordmarkAndControlHints() {
        Assert.Equal(6, DebugTerminalChrome.Wordmark.Length);
        Assert.Contains("(_)", DebugTerminalChrome.Wordmark[4], StringComparison.Ordinal);
        Assert.Contains("|___/|_|", DebugTerminalChrome.Wordmark[5], StringComparison.Ordinal);
        var rows = DebugTerminalChrome.Rows(InputLabels.English);
        Assert.Contains(rows, item => item.Keys.Contains("quit / exit", StringComparison.Ordinal));
        Assert.Contains(rows, item => item.Keys == "Tab");
        Assert.True(DebugTerminalChrome.ControlRowCount >= 1);
    }

    [Fact]
    public void Chrome_BunchedParensShareColor_LoneCloseDoesNot() {
        var dots = DebugTerminalChrome.BunchedParenMask(DebugTerminalChrome.Wordmark[4]);
        var sBody = DebugTerminalChrome.BunchedParenMask(DebugTerminalChrome.Wordmark[3]);
        var cluster = DebugTerminalChrome.Wordmark[4].IndexOf("(_)", StringComparison.Ordinal);
        Assert.True(cluster >= 0);
        Assert.True(dots[cluster]);
        Assert.True(dots[cluster + 1]);
        Assert.True(dots[cluster + 2]);
        Assert.Equal(3, DebugTerminalChrome.Wordmark[4].Count(ch => ch == '('));
        Assert.DoesNotContain(true, sBody);
        Assert.Contains(')', DebugTerminalChrome.Wordmark[3]);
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
