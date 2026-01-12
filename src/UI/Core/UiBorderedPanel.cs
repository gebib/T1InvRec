using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Panel plus a 1px (or thicker) hairline border, both from the 1×1 texel.
/// </summary>
public sealed class UiBorderedPanel : UiPanel {
    public Color Border { get; set; } = UiTheme.Border;
    public int Thickness { get; set; } = 1;

    public override void Draw(UiContext context) {
        base.Draw(context);
        UiDraw.Border(context, WorldBounds, Border, Thickness);
    }
}
