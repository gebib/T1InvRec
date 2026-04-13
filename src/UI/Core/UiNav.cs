using Microsoft.Xna.Framework;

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

    /// <summary>
    ///     Wheel notches only (no arrows). Same sign as <see cref="ListSteps"/>: positive = next / down,
    ///     vertical wheel first, then horizontal tilt.
    /// </summary>
    public static int WheelSteps(UiInputSnapshot input) {
        var steps = -Notches(input.WheelDelta);
        return steps != 0 ? steps : Notches(input.HorizontalWheelDelta);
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

    public static bool PointerMoved(UiInputSnapshot input, UiInputSnapshot previous) {
        return input.DesignPosition != previous.DesignPosition;
    }

    /// <summary>
    ///     Keyboard is moving selection this frame. Idle mouse hover must not steal highlight.
    /// </summary>
    public static bool KeySelects(UiInputSnapshot input, UiInputSnapshot previous) {
        return input.UpPressed(previous)
               || input.DownPressed(previous)
               || input.LeftPressed(previous)
               || input.RightPressed(previous)
               || input.TabPressed(previous)
               || input.FocusPrevPressed(previous)
               || input.HomePressed(previous)
               || input.EndPressed(previous)
               || input.PageUpPressed(previous)
               || input.PageDownPressed(previous)
               || input.NextTabPressed(previous)
               || input.PrevTabPressed(previous);
    }

    public const int PointerArmPixels = 8;

    public static bool PointerActivity(UiInputSnapshot input, UiInputSnapshot previous) {
        return input.PrimaryPressed(previous)
               || input.SecondaryPressed(previous)
               || input.MiddlePressed(previous);
    }

    /// <summary>
    ///     Hover is live only after a click or a real mouse move. Arrows and wheel freeze hover
    ///     so exactly one control stays active.
    /// </summary>
    public static bool NextPointerLive(bool live, UiInputSnapshot input, UiInputSnapshot previous, ref Point anchor) {
        if (KeySelects(input, previous) || Notches(input.WheelDelta) != 0 || Notches(input.HorizontalWheelDelta) != 0) {
            anchor = input.DesignPosition;
            return false;
        }

        if (PointerActivity(input, previous)) {
            return true;
        }

        if (!live) {
            var dist = Math.Abs(input.DesignPosition.X - anchor.X) + Math.Abs(input.DesignPosition.Y - anchor.Y);
            if (dist >= PointerArmPixels) {
                return true;
            }
        }

        return live;
    }

    /// <summary>
    ///     Pointer should take over highlight: hover is live and the mouse clicked or moved.
    /// </summary>
    public static bool PointerSelects(UiInputSnapshot input, UiInputSnapshot previous) {
        if (!input.PointerLive || KeySelects(input, previous)) {
            return false;
        }

        return PointerActivity(input, previous) || PointerMoved(input, previous);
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
    ///     Steps a virtualized list from the focused visible row.
    ///     When <paramref name="wrap"/> is false, a step off either end returns false so focus can leave.
    /// </summary>
    public static bool TryStepVisible(
        int focusedVisible,
        int scroll,
        int visibleCount,
        int totalCount,
        int steps,
        out int nextIndex,
        out int nextScroll,
        bool wrap = true) {
        nextIndex = scroll + focusedVisible;
        nextScroll = scroll;
        if (steps == 0 || totalCount <= 0 || focusedVisible < 0) {
            return false;
        }

        if (wrap) {
            nextIndex = WrapIndex(nextIndex, totalCount, steps);
            KeepVisible(nextIndex, ref nextScroll, visibleCount, totalCount);
            return true;
        }

        var candidate = nextIndex + steps;
        if (candidate < 0 || candidate >= totalCount) {
            return false;
        }

        nextIndex = candidate;
        KeepVisible(nextIndex, ref nextScroll, visibleCount, totalCount);
        return true;
    }
}
