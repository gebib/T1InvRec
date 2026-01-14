using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiCheckbox : UiElement, IUiFocusTarget {
    public Rectangle Bounds { get; set; }
    public string Label { get; set; } = "";
    public bool Checked { get; set; }
    public bool Hovered { get; private set; }
    public bool Focused { get; set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => false;
    public event Action<bool>? Changed;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        var box = Hit();
        Hovered = box.Contains(input.DesignPosition);
        if ((Hovered && input.PrimaryPressed(previousInput)) || (Focused && input.ActivatePressed(previousInput))) {
            Checked = !Checked;
            Changed?.Invoke(Checked);
        }
    }

    public override void Draw(UiContext context) {
        var box = new Rectangle(Bounds.X, Bounds.Y + (Bounds.Height - 28) / 2, 28, 28);
        UiDraw.Fill(context, box, UiTheme.BgRaised);
        UiDraw.Border(context, box, Hovered || Focused ? UiTheme.Orange : UiTheme.Border);
        if (Checked) {
            UiDraw.Fill(context, UiDraw.Inflate(box, -6, -6), UiTheme.Orange);
        }

        if (!string.IsNullOrEmpty(Label)) {
            UiDraw.Text(context, Label, new Vector2(box.Right + 12, Bounds.Y + 8), UiTheme.Text, UiType.Body);
        }
    }

    private Rectangle Hit() {
        return new Rectangle(Bounds.X, Bounds.Y, Math.Max(Bounds.Width, 28), Math.Max(Bounds.Height, 28));
    }
}
