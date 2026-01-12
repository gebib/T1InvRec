using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class BindingClashTests {
    [Fact]
    public void Defaults_HaveNoOverlappingChords() {
        var issues = BindingClash.Find(DefaultInputLayout.Create(), DefaultMenuLayout.Create());
        Assert.True(issues.Count == 0, string.Join("; ", issues));
    }

    [Fact]
    public void SameChord_TwoActions_IsReported() {
        var menu = DefaultMenuLayout.Create();
        menu.Bindings.Add(new MenuBinding { Action = MenuAction.Refresh, Key = "Enter" });
        var issues = BindingClash.Find(DefaultInputLayout.Create(), menu);
        Assert.Contains(issues, issue => issue.Contains("Confirm") && issue.Contains("Refresh"));
    }

    [Fact]
    public void CtrlShiftT_IsMenuReopenNotTerminal() {
        var game = DefaultInputLayout.Create();
        var menu = DefaultMenuLayout.Create();
        Assert.DoesNotContain(game.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "T" && b.Ctrl && b.Shift);
        Assert.Contains(menu.Bindings, b => b.Action == MenuAction.ReopenTab && b.Key == "T" && b.Ctrl && b.Shift);
        Assert.True(BindingClash.KeyboardTaken(game, menu, "T", true, true, false, editingGame: game.Bindings.First(b => b.Action == InputAction.ToggleTerminal)));
    }

    [Fact]
    public void ExtraChord_SameAction_IsAllowed() {
        var game = DefaultInputLayout.Create();
        Assert.False(BindingClash.KeyboardTaken(
            game,
            DefaultMenuLayout.Create(),
            "OemTilde",
            true,
            false,
            false,
            editingGame: game.Bindings.First(b => b.Action == InputAction.ToggleTerminal && b.Key == "OemTilde" && !b.Ctrl)));
    }

    [Fact]
    public void Migrate_OldCtrlShiftO_ReopenTab_MovesToT() {
        var menu = new MenuKeyLayout();
        menu.Bindings.Add(new MenuBinding { Action = MenuAction.ReopenTab, Key = "O", Ctrl = true, Shift = true });
        MenuLayoutStore.MigrateReopenTab(menu);
        Assert.Equal("T", menu.Bindings[0].Key);
    }

    [Fact]
    public void Migrate_ReplacesCtrlT_WithTildeChords() {
        var layout = new InputLayout();
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.ToggleTerminal,
            Key = "T",
            Ctrl = true,
            Shift = true,
            Contexts = [InputContext.Gameplay]
        });
        InputLayoutStore.EnsureToggleTerminal(layout);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "T" && b.Ctrl && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "OemTilde");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "T" && b.Ctrl && b.Alt);
        Assert.All(layout.Bindings.Where(b => b.Action == InputAction.ToggleTerminal), b => Assert.Contains(InputContext.Always, b.Contexts));
    }
}
