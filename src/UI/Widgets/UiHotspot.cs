using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Focus/Enter target for controls that are not a full widget (map panel, list rows).
/// </summary>
public sealed class UiHotspot : IUiFocusTarget {
    public Rectangle Bounds { get; set; }
    public Rectangle GroupBounds { get; set; }
    public bool Visible { get; set; } = true;
    public bool Disabled { get; set; }
    public bool Focused { get; set; }
    public event Action? Clicked;

    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible && !Disabled;
    public bool CaptureHorizontalArrows => false;
    public object? WheelScope { get; set; }
    public bool CaptureVerticalArrows { get; set; }
    public bool CapturePointerWheel { get; set; }

    public void Confirm() {
        if (CanFocus) {
            Clicked?.Invoke();
        }
    }

    public void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        _ = context;
        if (!CanFocus) {
            return;
        }

        if (input.PointerOver(FocusBounds)) {
            context?.PlayHoverSfx(this);
        }

        if (!UiFocusList.ActivatedThisFrame && input.PrimaryPressed(previous) && input.PointerOver(FocusBounds)) {
            Confirm();
        }
    }
}
