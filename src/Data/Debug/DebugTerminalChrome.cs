using T1InvRec.Data.Input;

namespace T1InvRec.Data.Debug;

/// <summary>
///     Fixed overlay chrome for the debug terminal: ASCII wordmark plus control hints.
///     Drawn by the client, not written into scrollback.
/// </summary>
public static class DebugTerminalChrome {
    /// <summary>Figlet-style "D.C.S.E Type1". Trailing spaces keep "Type1" aligned.</summary>
    public static readonly string[] Wordmark = [
        @"  ____   ____   ____   _____   _____                 _ ",
        @" |  _ \ / ___| / ___| | ____| |_   _|   _ _ __   ___/ |",
        @" | | | | |     \___ \ |  _|     | || | | | '_ \ / _ \ |",
        @" | |_| | |___ _ ___) || |___    | || |_| | |_) |  __/ |",
        @" |____(_)____(_)____(_)_____|   |_| \__, | .__/ \___|_|",
        @"                                    |___/|_|   "
    ];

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

    /// <summary>
    ///     True for a bunched <c>(...)</c> run on this line, including the brackets and interior.
    ///     Lone <c>)</c> glyphs in letter bodies are not marked.
    /// </summary>
    public static bool[] BunchedParenMask(string line) {
        var mask = new bool[line.Length];
        var i = 0;
        while (i < line.Length) {
            if (line[i] == '(') {
                var close = line.IndexOf(')', i + 1);
                if (close >= 0) {
                    for (var k = i; k <= close; k++) {
                        mask[k] = true;
                    }

                    i = close + 1;
                    continue;
                }
            }

            i++;
        }

        return mask;
    }
}
