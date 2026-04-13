using T1InvRec.Data.Debug;
using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class InputLabelsTests {
    [Fact]
    public void English_KeepsKeycapNames() {
        var labels = InputLabels.English;
        Assert.Equal("Tab", labels.Key("Tab"));
        Assert.Equal("Enter", labels.Key("Enter"));
        Assert.Equal("Esc", labels.Key("Escape"));
        Assert.Equal("Up Arrow", labels.Key("Up"));
        Assert.Equal("LMB", labels.Mouse("Left"));
        Assert.Equal("Mouse Back", labels.Mouse("XButton1"));
        Assert.Equal("Enter | Space",
            InputChord.FormatList(DefaultMenuLayout.Create().Bindings.Where(b => b.Action == MenuAction.Confirm)));
    }

    [Fact]
    public void German_UsesPrintedKeyNames() {
        var labels = From(InputLabels.EnglishFallback, new Dictionary<string, string> {
            ["ui.key.ctrl"] = "Strg",
            ["ui.key.shift"] = "Umschalt",
            ["ui.key.enter"] = "Eingabe",
            ["ui.key.tab"] = "Tab"
        });
        Assert.Equal("Strg+Eingabe", InputChord.Format(new InputBinding { Key = "Enter", Ctrl = true }, labels));
        Assert.Equal("Umschalt+Tab", InputChord.Format(new MenuBinding { Key = "Tab", Shift = true }, labels));
    }

    [Fact]
    public void Japanese_KeepsKeycap_AddsReadingWhenAmbiguous() {
        var labels = From(InputLabels.EnglishFallback, new Dictionary<string, string> {
            ["ui.key.tab"] = "Tab（タブ）",
            ["ui.key.enter"] = "Enter（確定）",
            ["ui.key.pageup"] = "PageUp（前ページ）"
        });
        Assert.Equal("Tab（タブ）", labels.Key("Tab"));
        Assert.Equal("Enter（確定）", labels.Key("Enter"));
        Assert.Contains("前ページ", labels.Key("PageUp"), StringComparison.Ordinal);
        Assert.Equal("Esc", labels.Key("Escape"));
    }

    [Fact]
    public void MenuAndBindRows_UseLocalizedNames() {
        var labels = From(InputLabels.EnglishFallback, new Dictionary<string, string> {
            ["ui.menu_action.confirm"] = "Bestätigen",
            ["ui.options.menu_row"] = "Menü · {0}",
            ["ui.bind.stop"] = "Stopp"
        });
        Assert.Equal("Menü · Bestätigen", labels.MenuRow(MenuAction.Confirm));
        Assert.Equal("Stopp", GameplayBinds.DisplayName(InputAction.Stop, labels));
    }

    [Fact]
    public void TerminalRows_TranslateKeysButKeepTypedCommands() {
        var labels = From(InputLabels.EnglishFallback, new Dictionary<string, string> {
            ["ui.key.tab"] = "Tab（タブ）",
            ["ui.terminal.ctrl.tab"] = "コマンドを補完",
            ["ui.terminal.ctrl.quit"] = "ターミナルを閉じる"
        });
        var rows = DebugTerminalChrome.Rows(labels);
        Assert.Contains(rows, r => r.Keys == "Tab（タブ）" && r.Hint == "コマンドを補完");
        Assert.Contains(rows, r => r.Keys == "quit / exit" && r.Hint == "ターミナルを閉じる");
        Assert.Contains(rows, r => r.Keys == "help");
        Assert.Contains(rows, r => r.Keys == "clear");
    }

    private static InputLabels From(Dictionary<string, string> fallback, Dictionary<string, string> overlay) {
        return new InputLabels(key => overlay.TryGetValue(key, out var value) ? value
            : fallback.TryGetValue(key, out var english) ? english : key);
    }
}
