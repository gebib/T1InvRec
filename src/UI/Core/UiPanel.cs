using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Solid fill relative to its parent. Uses the 1×1 white texel, never a panel PNG.
/// </summary>
public class UiPanel : UiElement {
    public Color Fill { get; set; } = UiTheme.Panel;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
    }

    public override void Draw(UiContext context) {
        UiDraw.Fill(context, WorldBounds, Fill);
    }
}
