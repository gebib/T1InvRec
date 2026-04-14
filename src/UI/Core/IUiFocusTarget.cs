using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

public interface IUiFocusTarget {
    Rectangle FocusBounds { get; }
    bool CanFocus { get; }
    bool Focused { get; set; }
    bool CaptureHorizontalArrows { get; }

    /// <summary>
    ///     Shared token for a table, list, or dropdown group. Tab and arrows treat the group as one
    ///     component until Enter opens it; the pointer wheel stays inside only while hovering it.
    /// </summary>
    object? WheelScope => null;

    /// <summary>
    ///     Stroke around the whole table/list while the group is the current component and not entered.
    /// </summary>
    Rectangle GroupBounds => default;

    /// <summary>When focused, up/down (and the vertical mouse wheel) stay inside this control.</summary>
    bool CaptureVerticalArrows => false;

    /// <summary>
    ///     Pointer over this control: the mouse wheel is for the control (cycle / scroll it), not focus travel.
    /// </summary>
    bool CapturePointerWheel => false;

    /// <summary>
    ///     When focused, typing owns Left/Right, Home/End, and Delete. Up/Down and Escape leave the field.
    ///     Tab and Ctrl+Tab still move / switch tabs.
    /// </summary>
    bool CaptureTextEdit => false;
}
