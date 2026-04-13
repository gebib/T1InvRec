using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

public interface IUiFocusTarget {
    Rectangle FocusBounds { get; }
    bool CanFocus { get; }
    bool Focused { get; set; }
    bool CaptureHorizontalArrows { get; }

    /// <summary>
    ///     Shared token for a table or dropdown. Pointer over this group keeps the wheel inside it.
    /// </summary>
    object? WheelScope => null;

    /// <summary>When focused, up/down (and the vertical mouse wheel) stay inside this control.</summary>
    bool CaptureVerticalArrows => false;

    /// <summary>
    ///     Pointer over this control: the mouse wheel is for the control (cycle / scroll it), not focus travel.
    /// </summary>
    bool CapturePointerWheel => false;

    /// <summary>When focused, frozen text-edit chords own arrows / Home / End / Delete; Tab still leaves the field.</summary>
    bool CaptureTextEdit => false;
}
