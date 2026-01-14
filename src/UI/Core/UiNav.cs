namespace T1InvRec.UI.Core;

/// <summary>
///     Mouse-wheel notches mapped onto the same up/down/left/right steps as the arrow keys.
///     Windows typically reports 120 per detent; both vertical and horizontal wheels are used.
/// </summary>
public static class UiNav {
    public const int Notch = 120;

    public static int Notches(int delta) {
        if (delta == 0) {
            return 0;
        }

        var n = delta / Notch;
        return n == 0 ? Math.Sign(delta) : n;
    }

    public static int ArrowVerticalSteps(UiInputSnapshot input, UiInputSnapshot previous) {
        var steps = 0;
        if (input.DownPressed(previous) || input.PageDownPressed(previous)) {
            steps++;
        }

        if (input.UpPressed(previous) || input.PageUpPressed(previous)) {
            steps--;
        }

        return steps;
    }

    /// <summary>Positive = down / next item (wheel toward the user, or Down arrow).</summary>
    public static int VerticalSteps(UiInputSnapshot input, UiInputSnapshot previous) {
        var steps = -Notches(input.WheelDelta);
        if (input.DownPressed(previous) || input.PageDownPressed(previous)) {
            steps++;
        }

        if (input.UpPressed(previous) || input.PageUpPressed(previous)) {
            steps--;
        }

        return steps;
    }

    /// <summary>Positive = right / next (tilt wheel right, or Right arrow).</summary>
    public static int HorizontalSteps(UiInputSnapshot input, UiInputSnapshot previous) {
        var steps = Notches(input.HorizontalWheelDelta);
        if (input.RightPressed(previous)) {
            steps++;
        }

        if (input.LeftPressed(previous)) {
            steps--;
        }

        return steps;
    }

    public static int ListSteps(UiInputSnapshot input, UiInputSnapshot previous) {
        var vertical = VerticalSteps(input, previous);
        return vertical != 0 ? vertical : HorizontalSteps(input, previous);
    }

    public static int WrapIndex(int index, int count, int steps) {
        if (count <= 0) {
            return 0;
        }

        var n = (index + steps) % count;
        return n < 0 ? n + count : n;
    }

    public static bool TryMoveIndex(ref int index, int count, int steps) {
        if (count <= 0 || steps == 0) {
            return false;
        }

        var next = WrapIndex(index, count, steps);
        if (next == index) {
            return false;
        }

        index = next;
        return true;
    }

    public static void KeepVisible(int index, ref int scroll, int visible, int count) {
        var vis = Math.Max(1, visible);
        if (index < scroll) {
            scroll = index;
        } else if (index >= scroll + vis) {
            scroll = index - vis + 1;
        }

        var max = Math.Max(0, count - vis);
        scroll = Math.Clamp(scroll, 0, max);
    }

    /// <summary>
    ///     Steps a virtualized list from the focused visible row, wrapping at both ends.
    /// </summary>
    public static bool TryStepVisible(
        int focusedVisible,
        int scroll,
        int visibleCount,
        int totalCount,
        int steps,
        out int nextIndex,
        out int nextScroll) {
        nextIndex = scroll + focusedVisible;
        nextScroll = scroll;
        if (steps == 0 || totalCount <= 0 || focusedVisible < 0) {
            return false;
        }

        nextIndex = WrapIndex(nextIndex, totalCount, steps);
        KeepVisible(nextIndex, ref nextScroll, visibleCount, totalCount);
        return true;
    }
}
