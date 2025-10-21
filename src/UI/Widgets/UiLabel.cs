using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiLabel : UiElement {
    public Vector2 Position { get; set; }
    public string Text { get; set; } = string.Empty;
    public Color Color { get; set; } = Color.White;
    public float Scale { get; set; } = 1f;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
    }

    public override void Draw(UiContext context) {
        if (!Visible || string.IsNullOrEmpty(Text)) {
            return;
        }

        SpriteFontText.Draw(context.SpriteBatch, context.Font, Text, Position, Color, Scale);
    }
}
