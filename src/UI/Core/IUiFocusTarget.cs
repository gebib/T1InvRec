using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

public interface IUiFocusTarget {
    Rectangle FocusBounds { get; }
    bool CanFocus { get; }
    bool Focused { get; set; }
    bool CaptureHorizontalArrows { get; }

    /// <summary>When focused, frozen text-edit chords own arrows / Home / End / Delete; Tab still leaves the field.</summary>
    bool CaptureTextEdit => false;
}
