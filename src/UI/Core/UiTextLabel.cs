using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Pixel-snapped label. Position is LocalBounds relative to the parent.
/// </summary>
public sealed class UiTextLabel : UiElement {
    public string Text { get; set; } = string.Empty;
    public Color Color { get; set; } = UiTheme.Text;
    public float Scale { get; set; } = UiType.Label;
    public bool CenterInBounds { get; set; }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
    }

    public override void Draw(UiContext context) {
        if (string.IsNullOrEmpty(Text)) {
            return;
        }

        if (CenterInBounds) {
            UiDraw.TextCentered(context, Text, WorldBounds, Color, Scale);
            return;
        }

        UiDraw.Text(context, Text, new Vector2(WorldBounds.X, WorldBounds.Y), Color, Scale);
    }
}
