using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class MenuLayoutTests {
    [Fact]
    public void Defaults_BindEveryMenuAction() {
        var layout = DefaultMenuLayout.Create();
        var bound = layout.Bindings.Select(b => b.Action).ToHashSet();
        foreach (var action in Enum.GetValues<MenuAction>()) {
            Assert.True(bound.Contains(action), $"Missing default menu binding for {action}");
        }
    }

    [Fact]
    public void Defaults_UseEverydayWindowsChords() {
        var layout = DefaultMenuLayout.Create();
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.Confirm && b.Key == "Enter");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.Confirm && b.Key == "Space" && !b.Ctrl && !b.Shift && !b.Alt);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.FocusNext && b.Key == "Tab" && !b.Ctrl && !b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.FocusPrev && b.Key == "Tab" && b.Shift && !b.Ctrl);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.CloseTab && b.Key == "W" && b.Ctrl);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.ReopenTab && b.Key == "T" && b.Ctrl && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.Refresh && b.Key == "F5");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.EditCell && b.Key == "F2");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.EditCell && b.Key == "Insert" && !b.Ctrl && !b.Shift && !b.Alt);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.OpenList && b.Key == "Down" && b.Alt);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.SelectRow && b.Key == "Space" && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.JumpStart && b.Key == "Home" && b.Ctrl);
    }

    [Fact]
    public void FormatList_ConfirmJoinsEnterAndSpace() {
        Assert.Equal(
            "Enter | Space",
            InputChord.FormatList(DefaultMenuLayout.Create().Bindings.Where(b => b.Action == MenuAction.Confirm)));
        var actions = DefaultMenuLayout.Create().Bindings.Select(b => b.Action).Distinct().ToList();
        Assert.Equal(actions.Count, Enum.GetValues<MenuAction>().Length);
        Assert.True(actions.Count < DefaultMenuLayout.Create().Bindings.Count);
    }

    [Fact]
    public void Matcher_CtrlTab_IsNextTabNotFocusNext() {
        var next = MenuMatcher.Read(DefaultMenuLayout.Create(), ["Tab"], true, false, false);
        Assert.True(next.NextTab);
        Assert.False(next.FocusNext);
        Assert.False(next.PrevTab);

        var prev = MenuMatcher.Read(DefaultMenuLayout.Create(), ["Tab"], true, true, false);
        Assert.True(prev.PrevTab);
        Assert.False(prev.FocusPrev);
        Assert.False(prev.NextTab);
        Assert.False(prev.FocusNext);
    }

    [Fact]
    public void Matcher_CtrlShiftT_IsReopenTabNotConfirm() {
        var nav = MenuMatcher.Read(DefaultMenuLayout.Create(), ["T"], true, true, false);
        Assert.True(nav.ReopenTab);
        Assert.False(nav.Confirm);
        Assert.False(nav.FocusNext);
    }

    [Fact]
    public void Matcher_AltDown_IsOpenListNotMoveDown() {
        var nav = MenuMatcher.Read(DefaultMenuLayout.Create(), ["Down"], false, false, true);
        Assert.True(nav.OpenList);
        Assert.False(nav.Down);
    }

    [Fact]
    public void Matcher_Space_IsConfirmNotSelectRow() {
        var space = MenuMatcher.Read(DefaultMenuLayout.Create(), ["Space"], false, false, false);
        Assert.True(space.Confirm);
        Assert.False(space.SelectRow);

        var shiftSpace = MenuMatcher.Read(DefaultMenuLayout.Create(), ["Space"], false, true, false);
        Assert.True(shiftSpace.SelectRow);
        Assert.False(shiftSpace.Confirm);
    }

    [Fact]
    public void MergeDefaults_AddsSpaceConfirmWithoutReplacingEnter() {
        var layout = new MenuKeyLayout();
        layout.Bindings.Add(new MenuBinding { Action = MenuAction.Confirm, Key = "Enter" });
        MenuLayoutStore.MergeDefaults(layout);
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.Confirm && b.Key == "Enter");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.Confirm && b.Key == "Space");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.EditCell && b.Key == "Insert");
        Assert.Contains(layout.Bindings, b => b.Action == MenuAction.PageDown);
    }

    [Fact]
    public void CommittedJson_LoadsAndCoversEveryAction() {
        var root = FindRepoRoot();
        var layout = MenuLayoutStore.LoadOrCreate(root);
        var bound = layout.Bindings.Select(b => b.Action).ToHashSet();
        foreach (var action in Enum.GetValues<MenuAction>()) {
            Assert.True(bound.Contains(action), $"Committed menu layout missing {action}");
        }
    }

    [Fact]
    public void MissingFile_WritesDefaults() {
        var temp = Path.Combine(Path.GetTempPath(), "t1-menu-" + Guid.NewGuid().ToString("N"));
        try {
            var layout = MenuLayoutStore.LoadOrCreate(temp, searchAncestors: false);
            var written = Path.Combine(temp, "config", "platform", "menu_layout.json");
            Assert.True(File.Exists(written));
            Assert.Contains(layout.Bindings, b => b.Action == MenuAction.ReopenTab);
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, true);
            }
        }
    }

    private static string FindRepoRoot() {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++) {
            if (File.Exists(Path.Combine(dir.FullName, "config", "platform", "menu_layout.json"))
                || File.Exists(Path.Combine(dir.FullName, "T1InvRec.sln"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Repo root not found.");
    }
}
