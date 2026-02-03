using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiSlider : UiElement, IUiFocusTarget {
    private bool _dragging;

    public Rectangle Bounds { get; set; }
    public string Label { get; set; } = "";
    public int Value { get; set; } = 100;
    public int Min { get; set; }
    public int Max { get; set; } = 100;
    public event Action<int>? Changed;
    public bool Hovered { get; private set; }
    public bool Focused { get; set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => true;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        var bar = BarRect();
        Hovered = input.PointerOver(bar) || _dragging;
        if (Focused) {
            var steps = UiNav.HorizontalSteps(input, previousInput);
            if (steps != 0) {
                Nudge(steps * 5);
            }
        }

        if (input.PrimaryDown && (input.PointerOver(bar) || _dragging)) {
            _dragging = true;
            var t = Math.Clamp((input.DesignPosition.X - bar.X) / (float)Math.Max(1, bar.Width), 0f, 1f);
            var next = Min + (int)Math.Round(t * (Max - Min));
            if (next != Value) {
                Value = next;
                Changed?.Invoke(Value);
            }
        } else {
            _dragging = false;
        }
    }

    public override void Draw(UiContext context) {
        UiDraw.Text(context, Label, new Vector2(Bounds.X, Bounds.Y + 8), UiTheme.Text, UiType.Body);
        var bar = BarRect();
        UiDraw.Fill(context, bar, UiTheme.BgRaised);
        if (Hovered || Focused) {
            UiDraw.OrangeEdge(context, bar);
        } else {
            UiDraw.Border(context, bar, UiTheme.Border);
        }

        var t = Max == Min ? 0 : (Value - Min) / (float)(Max - Min);
        var fillW = (int)(bar.Width * t);
        if (fillW > 0) {
            UiDraw.Fill(context, new Rectangle(bar.X, bar.Y, fillW, bar.Height), UiTheme.CyanSoft);
        }

        UiDraw.Fill(context, new Rectangle(bar.X + fillW - 4, bar.Y - 3, 8, bar.Height + 6), UiTheme.Text);
        UiDraw.TextRight(context, Value + "%", new Vector2(Bounds.Right, Bounds.Y + 8), UiTheme.Text, UiType.Body);
    }

    private void Nudge(int delta) {
        var next = Math.Clamp(Value + delta, Min, Max);
        if (next == Value) {
            return;
        }

        Value = next;
        Changed?.Invoke(Value);
    }

    private Rectangle BarRect() {
        var valueWidth = Math.Min(280, Bounds.Width);
        var bar = new Rectangle(Bounds.Right - valueWidth, Bounds.Y + (Bounds.Height - 10) / 2, valueWidth - 64, 10);
        return bar;
    }
}
