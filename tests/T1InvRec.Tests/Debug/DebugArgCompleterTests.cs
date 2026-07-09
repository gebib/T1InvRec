using T1InvRec.Data.Debug;
using T1InvRec.Data.Debug.Commands;

namespace T1InvRec.Tests.Debug;

public sealed class DebugArgCompleterTests {
    private static DebugTerminalSession Session() {
        return new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), new DebugRuntimeState());
    }

    [Fact]
    public void TokenAtCaret_TrailingSpace_IsNewArgument() {
        Assert.True(DebugLineParser.TryTokenAtCaret("goto ", 5, out var start, out var length, out var index));
        Assert.Equal(1, index);
        Assert.Equal(0, length);
        Assert.Equal(5, start);
    }

    [Fact]
    public void TabComplete_FillsMapIdFromTitleFragment() {
        var session = Session();
        session.InsertText("auto_skirmish Hilo");
        Assert.Contains("Hilo", session.SuggestionHint, StringComparison.OrdinalIgnoreCase);
        Assert.True(session.TabComplete());
        Assert.StartsWith("auto_skirmish Sk_1v1_hilo", session.InputLine, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TabComplete_FillsGotoScreen() {
        var session = Session();
        session.InsertText("goto skir");
        Assert.True(session.TabComplete());
        Assert.Equal("goto skirmish ", session.InputLine);
    }

    [Fact]
    public void TabComplete_TypedSpaceOnGoto_FillsFirstScreen() {
        var session = Session();
        session.InsertText("goto ");
        Assert.True(session.TabComplete());
        Assert.Equal("goto screen", session.InputLine);
        Assert.True(session.TabComplete());
        Assert.StartsWith("goto ", session.InputLine, StringComparison.Ordinal);
        Assert.True(session.InputLine.Length > "goto screen".Length);
    }

    [Fact]
    public void TabComplete_FillsToggle() {
        var session = Session();
        session.InsertText("fog tr");
        Assert.Equal("ue", session.SuggestionSuffix);
        Assert.True(session.AcceptSuggestion());
        Assert.Equal("fog true ", session.InputLine);
    }

    [Fact]
    public void Suggest_UnknownArgFallsBackToMapCatalog() {
        var session = Session();
        session.InsertText("give Hilo");
        Assert.Contains("hilo", session.SuggestionHint, StringComparison.OrdinalIgnoreCase);
        Assert.True(session.TabComplete());
        Assert.Contains("Sk_1v1_hilo", session.InputLine, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Suggest_MapDoesNotBlockCommandSubmit() {
        var session = Session();
        session.InsertText("list_maps");
        session.Submit();
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("list_maps:", StringComparison.Ordinal));
    }

    [Fact]
    public void Progress_RendersBarAndSpinner() {
        var progress = new DebugTerminalProgress();
        progress.Begin("spawn", 0);
        var empty = progress.Render(0);
        Assert.Contains("0%", empty, StringComparison.Ordinal);
        Assert.Contains("spawn", empty, StringComparison.Ordinal);
        Assert.Contains("[", empty, StringComparison.Ordinal);
        progress.Set(50);
        var half = progress.Render(0);
        Assert.Contains("50%", half, StringComparison.Ordinal);
        Assert.Contains('#', half);
        Assert.Contains('-', half);
        progress.Set(-1, "working");
        var spin = progress.Render(0);
        Assert.Contains("working", spin, StringComparison.Ordinal);
        Assert.DoesNotContain("%", spin, StringComparison.Ordinal);
        Assert.Contains('|', spin);
    }

    [Fact]
    public void ExternalPump_LeavesWorkUntilTick() {
        var session = Session();
        session.PumpWorkExternally = true;
        var left = 3;
        session.EnqueueWork(new DebugCallbackWork(
            "job",
            () => --left > 0,
            () => "job done",
            DebugLogKind.Output,
            () => (3 - left) * 50));
        Assert.True(session.Progress.Active);
        Assert.True(session.TickWork());
        Assert.True(session.Progress.Active);
        Assert.Contains('%', session.Progress.Render(0.2));
        session.DrainWork();
        Assert.False(session.Progress.Active);
        Assert.Contains(session.Scrollback, line =>
            line.Kind == DebugLogKind.Output && line.Text.Contains("job done", StringComparison.Ordinal));
    }

    [Fact]
    public void RankCatalog_NamesAreSuggested() {
        var session = Session();
        session.InsertText("set_rank Cad");
        Assert.True(session.TabComplete());
        Assert.StartsWith("set_rank Cadet", session.InputLine, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TabComplete_FillsTimeOfDayHour() {
        var session = Session();
        session.InsertText("time_of_day 22");
        Assert.True(session.TabComplete());
        Assert.Equal("time_of_day 22 ", session.InputLine);
        session.ApplyEdit(T1InvRec.Data.Input.TextEditAction.SelectAll);
        session.ApplyEdit(T1InvRec.Data.Input.TextEditAction.Backspace);
        session.InsertText("time_of_day f");
        Assert.True(session.TabComplete());
        Assert.Equal("time_of_day false ", session.InputLine);
    }

    [Fact]
    public void TabComplete_GiveFundToggle_FillsTrueFalse() {
        var session = Session();
        session.InsertText("give_fund t");
        Assert.True(session.TabComplete());
        Assert.Equal("give_fund true ", session.InputLine);
    }
}
