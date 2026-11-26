using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class InputLayoutTests {
    [Fact]
    public void Defaults_BindEveryAction() {
        var layout = DefaultInputLayout.Create();
        var bound = layout.BoundActions().ToHashSet();
        foreach (var action in Enum.GetValues<InputAction>()) {
            Assert.True(bound.Contains(action), $"Missing default binding for {action}");
        }
    }

    [Fact]
    public void Defaults_IncludeGddSection9Keys() {
        var layout = DefaultInputLayout.Create();
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Cheer && b.Key == "C");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.SelectType && b.Key == "T" && b.Taps == 1);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.SelectTypeAll && b.Key == "T" && b.Taps == 2);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.SelectAllMap && b.Key == "P" && b.Taps == 2);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.PauseOrBack && b.Key == "Escape" && b.Contexts.Contains(InputContext.Text));
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.PauseOrBack && b.Mouse == "XButton1" && !b.Contexts.Contains(InputContext.Gameplay));
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.MenuForward && b.Mouse == "XButton2");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "OemTilde" && !b.Ctrl && !b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "OemTilde" && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "T" && b.Ctrl && b.Alt);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Key == "T" && b.Ctrl && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ToggleTerminal && b.Contexts.Contains(InputContext.Always));
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Pan && b.Mouse == "Right" && b.Hold);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.AttackMove && b.Mouse == "Left" && b.Ctrl && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ForceAttack && b.Mouse == "Left" && b.Ctrl && !b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.ControlGroupAssign && b.Ctrl && b.Slot == 1);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.CameraBookmark && b.Ctrl && b.Slot == 12);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Ally && b.Key == "A");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Left" && b.Hold);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Middle" && b.Hold);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Left");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Middle");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Beacon && b.Key == "B");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.Beacon && b.Mouse == "Middle");
    }

    [Fact]
    public void ChatBinds_SkipYWhenSelectEliteOwnsIt_AddUWhenFree() {
        var layout = DefaultInputLayout.Create();
        ChatBinds.EnsureConventions(layout);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.Chat && b.Key == "Y");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.TeamChat && b.Key == "Enter" && b.Shift);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.TeamChat && b.Key == "U" && !b.Shift);
        var stolen = DefaultInputLayout.Create();
        stolen.Bindings.Add(new InputBinding {
            Action = InputAction.Stop,
            Key = "U",
            Contexts = [InputContext.Gameplay]
        });
        ChatBinds.EnsureConventions(stolen);
        Assert.DoesNotContain(stolen.Bindings, b => b.Action == InputAction.TeamChat && b.Key == "U");
    }

    [Fact]
    public void GameplayList_IncludesMouseActions_SkipsFrozenMeta() {
        var layout = DefaultInputLayout.Create();
        var actions = GameplayBinds.Unique(layout).ToHashSet();
        Assert.Contains(InputAction.Stop, actions);
        Assert.Contains(InputAction.Chat, actions);
        Assert.Contains(InputAction.Select, actions);
        Assert.Contains(InputAction.BoxSelect, actions);
        Assert.Contains(InputAction.LassoSelect, actions);
        Assert.Contains(InputAction.Pan, actions);
        Assert.Contains(InputAction.Command, actions);
        Assert.Contains(InputAction.AttackMove, actions);
        Assert.Contains(InputAction.ForceAttack, actions);
        Assert.DoesNotContain(InputAction.PauseOrBack, actions);
        Assert.DoesNotContain(InputAction.ToggleTerminal, actions);
        Assert.DoesNotContain(InputAction.MenuForward, actions);
    }

    [Fact]
    public void GameplayList_CollapsesNumberedKeyRuns() {
        var layout = DefaultInputLayout.Create();
        Assert.Equal(
            "Ctrl+F1 ... F12",
            InputChord.FormatList(GameplayBinds.For(layout, InputAction.CameraBookmark)));
        Assert.Equal(
            "1 ... 9",
            InputChord.FormatList(GameplayBinds.For(layout, InputAction.ControlGroupSelect)));
        Assert.Equal(
            "Ctrl+1 ... 9",
            InputChord.FormatList(GameplayBinds.For(layout, InputAction.ControlGroupAssign)));
        Assert.Equal("S", InputChord.FormatList(GameplayBinds.For(layout, InputAction.Stop)));
    }

    [Fact]
    public void FormatList_JoinsAlternateChordsWithBar() {
        var bindings = new[] {
            new InputBinding { Action = InputAction.Stop, Key = "S" },
            new InputBinding { Action = InputAction.Stop, Key = "X" }
        };
        Assert.Equal("S | X", InputChord.FormatList(bindings));
        Assert.Equal(
            "Enter | Space",
            InputChord.FormatList(DefaultMenuLayout.Create().Bindings.Where(b => b.Action == MenuAction.Confirm)));
    }

    [Fact]
    public void EnsurePauseOrBackText_AddsTypingContext() {
        var layout = new InputLayout();
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.PauseOrBack,
            Key = "Escape",
            Contexts = [InputContext.Gameplay]
        });
        InputLayoutStore.EnsurePauseOrBackText(layout);
        Assert.Contains(layout.Bindings[0].Contexts, c => c == InputContext.Text);
    }

    [Fact]
    public void EnsureMouseBrowseButtons_AddsFrozenSideButtons() {
        var layout = new InputLayout();
        InputLayoutStore.EnsureMouseBrowseButtons(layout);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.PauseOrBack && b.Mouse == "XButton1");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.MenuForward && b.Mouse == "XButton2");
        var back = layout.Bindings.Single(b => b.Mouse == "XButton1");
        Assert.DoesNotContain(InputContext.Gameplay, back.Contexts);
    }

    [Fact]
    public void EnsureMarqueeBinds_AddsLassoMiddleWhenOnlyBoxLeft() {
        var layout = new InputLayout();
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.BoxSelect,
            Mouse = "Left",
            Hold = true,
            Contexts = [InputContext.Gameplay]
        });
        InputLayoutStore.EnsureMarqueeBinds(layout);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Left" && b.Hold);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Middle" && b.Hold);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Left");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Middle");
    }

    [Fact]
    public void EnsureMarqueeBinds_SwapsPreviousLassoLeftDefault() {
        var layout = new InputLayout();
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.LassoSelect,
            Mouse = "Left",
            Hold = true,
            Contexts = [InputContext.Gameplay]
        });
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.BoxSelect,
            Mouse = "Middle",
            Hold = true,
            Contexts = [InputContext.Gameplay]
        });
        InputLayoutStore.EnsureMarqueeBinds(layout);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Left" && b.Hold);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Middle" && b.Hold);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Left");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Middle");
    }

    [Fact]
    public void CommittedJson_LoadsAndCoversEveryAction() {
        var root = FindRepoRoot();
        var layout = InputLayoutStore.LoadOrCreate(root);
        var bound = layout.BoundActions().ToHashSet();
        foreach (var action in Enum.GetValues<InputAction>()) {
            Assert.True(bound.Contains(action), $"Committed layout missing {action}");
        }

        Assert.Contains(layout.Bindings, b => b.Action == InputAction.Beacon && b.Key == "B");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.Beacon && b.Mouse == "Middle");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Left" && b.Hold);
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Middle" && b.Hold);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.LassoSelect && b.Mouse == "Left");
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Middle");
    }

    [Fact]
    public void MissingFile_WritesDefaults() {
        var temp = Path.Combine(Path.GetTempPath(), "t1-input-" + Guid.NewGuid().ToString("N"));
        try {
            var layout = InputLayoutStore.LoadOrCreate(temp, searchAncestors: false);
            var written = Path.Combine(temp, "config", "platform", "input_layout.json");
            Assert.True(File.Exists(written));
            Assert.Contains(layout.Bindings, b => b.Action == InputAction.Cheer);
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, true);
            }
        }
    }

    private static string FindRepoRoot() {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++) {
            if (File.Exists(Path.Combine(dir.FullName, "config", "platform", "input_layout.json"))
                || File.Exists(Path.Combine(dir.FullName, "T1InvRec.sln"))) {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Repo root not found.");
    }
}
