using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiButton : UiElement {
    private bool _hover;
    private bool _pressed;

    public Rectangle Bounds { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool Selected { get; set; }
    public event Action? Clicked;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            _hover = false;
            _pressed = false;
            return;
        }

        _hover = Bounds.Contains(input.DesignPosition);
        var down = _hover && input.PrimaryDown;

        if (_pressed && !down && _hover) {
            Clicked?.Invoke();
        }

        _pressed = down;
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        var fill = Selected
            ? new Color(70, 130, 200)
            : _hover
                ? new Color(58, 58, 66)
                : new Color(42, 42, 48);

        var border = Selected ? new Color(120, 180, 255) : new Color(90, 90, 100);

        context.SpriteBatch.Draw(context.Pixel, Bounds, fill);
        DrawBorder(context, Bounds, border, 2);

        var size = SpriteFontText.Measure(context.Font, Text);
        var pos = new Vector2(
            Bounds.X + (Bounds.Width - size.X) * 0.5f,
            Bounds.Y + (Bounds.Height - size.Y) * 0.5f);
        SpriteFontText.Draw(context.SpriteBatch, context.Font, Text, pos, Color.White);
    }

    private static void DrawBorder(UiContext context, Rectangle bounds, Color color, int thickness) {
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, thickness), color);
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(bounds.X, bounds.Bottom - thickness, bounds.Width, thickness), color);
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(bounds.X, bounds.Y, thickness, bounds.Height), color);
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, bounds.Height), color);
    }
}
