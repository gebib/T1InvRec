using T1InvRec.Data.Input;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Fixed overlay chrome for the debug terminal: title plus control hints.
///     Drawn by the client, not written into scrollback.
/// </summary>
public static class DebugTerminalChrome {
    public const string Title = "T1InvRec";

    public static IReadOnlyList<(string Keys, string Hint)> Rows(InputLabels labels) {
        return [
            (labels.Key("Tab"), labels.T("ui.terminal.ctrl.tab")),
            (labels.Shift + "+" + labels.Key("Tab"), labels.T("ui.terminal.ctrl.shift_tab")),
            (labels.Key("Enter"), labels.T("ui.terminal.ctrl.enter")),
            (labels.JoinPair(labels.Key("Up"), labels.Key("Down")), labels.T("ui.terminal.ctrl.history")),
            (labels.JoinPair(labels.Key("PageUp"), labels.Key("PageDown")), labels.T("ui.terminal.ctrl.scroll")),
            (labels.Key("Escape"), labels.T("ui.terminal.ctrl.esc")),
            ("quit / exit", labels.T("ui.terminal.ctrl.quit")),
            ("help", labels.T("ui.terminal.ctrl.help")),
            ("clear", labels.T("ui.terminal.ctrl.clear"))
        ];
    }

    public static int ControlRowCount => (9 + 1) / 2;

    public static bool IsTypedCommand(string keys) {
        return keys is "help" or "clear" or "quit / exit";
    }
}
