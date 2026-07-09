using T1InvRec.Data.Debug;
using T1InvRec.Data.Debug.Commands;

namespace T1InvRec.Tests.Debug;

public sealed class DebugCommandParamTests {
    [Fact]
    public void FromUsage_Give_TwoRequiredCamelNames() {
        var parms = DebugCommandParams.FromUsage("give <resource> <intNumber>");
        Assert.Equal(2, parms.Count);
        Assert.Equal("resource", parms[0].Name);
        Assert.True(parms[0].Required);
        Assert.Equal("credits", parms[0].Default);
        Assert.Equal("intNumber", parms[1].Name);
        Assert.True(parms[1].Required);
        Assert.Equal("1", parms[1].Default);
    }

    [Fact]
    public void FromUsage_Spawn_OptionalCount() {
        var parms = DebugCommandParams.FromUsage("spawn <defId> [intNumber]");
        Assert.Equal(2, parms.Count);
        Assert.Equal("defId", parms[0].Name);
        Assert.True(parms[0].Required);
        Assert.Equal("intNumber", parms[1].Name);
        Assert.False(parms[1].Required);
        Assert.Equal("1", parms[1].Default);
    }

    [Fact]
    public void FromUsage_AutoSkirmish_CamelSlots() {
        var parms = DebugCommandParams.FromUsage(DebugPlayCommands.AutoUsage);
        Assert.True(parms.Count >= 4);
        Assert.Equal("isEnabled", parms[0].Name);
        Assert.False(parms[0].Required);
        Assert.Equal("aiDifficultyLevel", parms[1].Name);
        Assert.Equal("map", parms[2].Name);
        Assert.Equal("numberOfTeams", parms[3].Name);
    }

    [Fact]
    public void FromUsage_SingleArg_HasTemplate() {
        var parms = DebugCommandParams.FromUsage("goto <screen>");
        Assert.Single(parms);
        Assert.Equal("screen", parms[0].Name);
        Assert.True(DebugCommandParams.HasTemplate(parms));
        Assert.Equal("intNumber", DebugCommandParams.FromUsage("spawn_infantry <intNumber>")[0].Name);
        Assert.Equal("isEnabled", DebugCommandParams.FromUsage("fog [isEnabled]")[0].Name);
        var giveFund = DebugCommandParams.FromUsage(GiveFundDebugCommands.Usage);
        Assert.Single(giveFund);
        Assert.Equal("toAi", giveFund[0].Name);
        Assert.False(giveFund[0].Required);
        Assert.Equal("false", giveFund[0].Default);
    }

    [Fact]
    public void Bind_ReplacesPlaceholdersWithDefaults_OmitsWhenNoDefault() {
        var give = DebugCommandParams.FromUsage("give <resource> <intNumber>");
        var bound = DebugCommandParams.Bind(["give", "resource", "50"], give);
        Assert.Equal(["give", "credits", "50"], bound);

        var auto = DebugCommandParams.FromUsage(DebugPlayCommands.AutoUsage);
        var stripped = DebugCommandParams.Bind(["auto_skirmish", "isEnabled", "3", "map"], auto);
        Assert.Equal(["auto_skirmish", "3"], stripped);
    }

    [Fact]
    public void TabComplete_FillsCamelPlaceholders() {
        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), new DebugRuntimeState());
        session.InsertText("give ");
        Assert.Contains(session.RemainingPlaceholders, p => p.Name == "resource");
        Assert.True(session.TabComplete());
        Assert.Equal("give resource intNumber", session.InputLine);
    }

    [Fact]
    public void TabComplete_SingleArgCommand_FillsCamelName() {
        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), new DebugRuntimeState());
        session.InsertText("spawn_infantry");
        Assert.True(session.TabComplete());
        Assert.Equal("spawn_infantry intNumber", session.InputLine);

        session.ApplyEdit(T1InvRec.Data.Input.TextEditAction.SelectAll);
        session.ApplyEdit(T1InvRec.Data.Input.TextEditAction.Backspace);
        session.InsertText("auto_skirmis");
        Assert.True(session.TabComplete());
        Assert.Equal("auto_skirmis isEnabled aiDifficultyLevel map numberOfTeams", session.InputLine);
    }

    [Fact]
    public void Submit_GivePlaceholder_UsesDefaultResource() {
        var registry = new DebugCommandRegistry();
        string? seen = null;
        registry.Register("give", "give <resource> <intNumber>", "", "Test", ctx => seen = string.Join(' ', ctx.Args));
        var session = new DebugTerminalSession(registry, new DebugRuntimeState());
        session.InsertText("give resource 99");
        session.Submit();
        Assert.Equal("credits 99", seen);
    }

    [Fact]
    public void Paint_MarksRequiredAndOptionalPlaceholders() {
        var spawn = DebugCommandParams.FromUsage("spawn <defId> [intNumber]");
        var paint = DebugCommandParams.Paint("spawn defId intNumber", spawn);
        Assert.Contains(paint, part => part.Placeholder && part.Required && part.Text == "defId");
        Assert.Contains(paint, part => part.Placeholder && !part.Required && part.Text == "intNumber");
        var edited = DebugCommandParams.Paint("spawn light_tank 4", spawn);
        Assert.DoesNotContain(edited, part => part.Placeholder);
    }

    [Fact]
    public void RightArrow_AcceptsPlaceholderGhost() {
        var session = new DebugTerminalSession(DebugCommandCatalog.CreateDefault(), new DebugRuntimeState());
        session.InsertText("spawn");
        Assert.True(session.RemainingPlaceholders.Count >= 2);
        Assert.True(session.AcceptSuggestion());
        Assert.Contains("defId", session.InputLine, StringComparison.Ordinal);
        Assert.Contains("intNumber", session.InputLine, StringComparison.Ordinal);
    }
}
