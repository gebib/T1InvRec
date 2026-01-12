using Microsoft.Xna.Framework.Input;

namespace T1InvRec.UI.Core;

/// <summary>
///     OS mouse shape. The I-beam is requested by editable text; <see cref="Apply" /> runs once per frame.
/// </summary>
public static class UiCursor {
    public static bool WantText { get; private set; }

    public static void BeginFrame() {
        WantText = false;
    }

    public static void RequestText() {
        WantText = true;
    }

    public static void Apply() {
        Mouse.SetCursor(WantText ? MouseCursor.IBeam : MouseCursor.Arrow);
    }
}
