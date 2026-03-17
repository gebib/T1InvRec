namespace T1InvRec.UI.Core;

/// <summary>
///     Chrome-style page-tab chords: Ctrl+Tab / Ctrl+Shift+Tab switch the strip
///     immediately. Hover, focus, and open lists on the page do not consume them.
/// </summary>
public static class UiPageTabs {
    public static int Step(UiInputSnapshot input, UiInputSnapshot previous) {
        if (input.NextTabPressed(previous)) {
            return 1;
        }

        if (input.PrevTabPressed(previous)) {
            return -1;
        }

        return 0;
    }

    public static bool TryCycle(ref int index, int count, UiInputSnapshot input, UiInputSnapshot previous) {
        var step = Step(input, previous);
        if (step == 0 || count <= 0) {
            return false;
        }

        index = UiNav.WrapIndex(index, count, step);
        return true;
    }
}
