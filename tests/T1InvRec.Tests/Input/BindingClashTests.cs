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

    [Fact]
    public void MouseTapAndDrag_OverlapForUserRemap() {
        var tap = new InputBinding { Mouse = "Left", Contexts = [InputContext.Gameplay] };
        var drag = new InputBinding { Mouse = "Left", Hold = true, Contexts = [InputContext.Gameplay] };
        Assert.True(InputChord.Overlaps(tap, drag));
        Assert.False(InputChord.Overlaps(tap, new InputBinding { Mouse = "Right", Contexts = [InputContext.Gameplay] }));
        Assert.False(InputChord.Overlaps(
            tap,
            new InputBinding { Mouse = "Left", Ctrl = true, Contexts = [InputContext.Gameplay] }));
    }

    [Fact]
    public void RemappableConflicts_ListsSharedMouse() {
        var layout = DefaultInputLayout.Create();
        var captured = new InputBinding { Mouse = "Left", Contexts = [InputContext.Gameplay] };
        var conflicts = BindingClash.RemappableConflicts(layout, captured, InputAction.Stop);
        Assert.Contains(conflicts, b => b.Action == InputAction.Select);
        Assert.Contains(conflicts, b => b.Action == InputAction.BoxSelect);
        Assert.Contains(conflicts, b => b.Action == InputAction.Command);
        Assert.DoesNotContain(conflicts, b => b.Action == InputAction.LassoSelect);
        Assert.DoesNotContain(conflicts, b => b.Action == InputAction.Pan);
        Assert.DoesNotContain(conflicts, b => b.Action == InputAction.Stop);
    }

    [Fact]
    public void Steal_UnbindsPreviousAndKeepsTheRow() {
        var layout = DefaultInputLayout.Create();
        var captured = new InputBinding { Mouse = "Left", Contexts = [InputContext.Gameplay] };
        var steal = BindingClash.RemappableConflicts(layout, captured, InputAction.Stop);
        GameplayBinds.ApplyCapture(layout, InputAction.Stop, captured, steal);
        Assert.Equal("Left", layout.Bindings.Single(b => b.Action == InputAction.Stop).Mouse);
        Assert.Contains(GameplayBinds.Unique(layout), a => a == InputAction.Select);
        Assert.True(GameplayBinds.For(layout, InputAction.Select).All(InputChord.IsEmpty));
    }

    [Fact]
    public void Escape_IsReserved() {
        var layout = DefaultInputLayout.Create();
        Assert.True(BindingClash.Reserved(layout, new InputBinding { Key = "Escape", Contexts = [InputContext.Gameplay] }));
        Assert.False(BindingClash.Reserved(layout, new InputBinding { Key = "S", Contexts = [InputContext.Gameplay] }));
    }
}
