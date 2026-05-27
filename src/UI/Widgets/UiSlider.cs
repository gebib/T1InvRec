using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiSlider : UiElement, IUiFocusTarget {
    private bool _dragging;

    public Rectangle Bounds { get; set; }
    public string Label { get; set; } = "";
    public int Value { get; set; } = 50;
    public int Min { get; set; }
    public int Max { get; set; } = 100;
    public int Step { get; set; } = 5;
    public bool ShowFill { get; set; } = true;
    public bool ShowPercent { get; set; } = true;
    public int[]? Stops { get; set; }
    public bool ShowTicks { get; set; }
    public Func<int, string>? FormatValue { get; set; }
    public event Action<int>? Changed;
    public bool Hovered { get; private set; }
    public bool Focused { get; set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => true;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        var bar = BarRect();
        Hovered = input.PointerOver(bar) || _dragging;
        if (Hovered) {
            context?.PlayHoverSfx(this);
        }
        if (Focused) {
            var steps = UiNav.HorizontalSteps(input, previousInput);
            if (steps != 0) {
                Nudge(steps);
            }
        }

        if (input.PrimaryDown && (input.PointerOver(bar) || _dragging)) {
            _dragging = true;
            var t = Math.Clamp((input.DesignPosition.X - bar.X) / (float)Math.Max(1, bar.Width), 0f, 1f);
            SetValue(ValueFromT(t));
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

        var t = FillT();
        var fillW = (int)(bar.Width * t);
        if (ShowFill && fillW > 0) {
            UiDraw.Fill(context, new Rectangle(bar.X, bar.Y, fillW, bar.Height), UiTheme.CyanSoft);
        }

        UiDraw.Fill(context, new Rectangle(bar.X + fillW - 4, bar.Y - 3, 8, bar.Height + 6), UiTheme.Text);
        DrawTicks(context, bar);
        var text = FormatValue?.Invoke(Value) ?? (ShowPercent ? Value + "%" : "");
        if (!string.IsNullOrEmpty(text)) {
            var right = ShowTicks ? bar.X - 12 : Bounds.Right;
            var color = ShowTicks ? TickColor(Value) : UiTheme.Text;
            UiDraw.TextRight(context, text, new Vector2(right, Bounds.Y + 8), color, UiType.Body);
        }
    }

    private void DrawTicks(UiContext context, Rectangle bar) {
        if (!ShowTicks || Stops is not { Length: > 1 }) {
            return;
        }

        var last = Stops.Length - 1;
        for (var i = 0; i < Stops.Length; i++) {
            var stop = Stops[i];
            var tx = bar.X + (int)MathF.Round(bar.Width * (i / (float)last));
            tx = Math.Clamp(tx, bar.X, bar.Right - 1);
            var color = TickColor(stop);
            UiDraw.Fill(context, new Rectangle(tx, bar.Bottom + 1, 2, 7), color);
            UiDraw.TextCentered(
                context,
                TickLabel(stop),
                new Rectangle(tx - 16, bar.Bottom + 8, 32, 16),
                color,
                UiType.Caption);
        }
    }

    private static string TickLabel(int value) {
        return value > 0 ? "+" + value : value.ToString();
    }

    private static Color TickColor(int value) {
        if (value < 0) {
            return UiTheme.Cyan;
        }

        return value == 1 ? UiTheme.Green : UiTheme.Red;
    }

    private void Nudge(int direction) {
        if (Stops is { Length: > 0 }) {
            var i = StopIndex();
            SetValue(Stops[Math.Clamp(i + Math.Sign(direction), 0, Stops.Length - 1)]);
            return;
        }

        SetValue(Math.Clamp(Value + direction * Math.Max(1, Step), Min, Max));
    }

    private void SetValue(int next) {
        if (next == Value) {
            return;
        }

        Value = next;
        Changed?.Invoke(Value);
    }

    private int ValueFromT(float t) {
        if (Stops is { Length: > 0 }) {
            var chunks = Stops.Length;
            var i = t >= 1f ? chunks - 1 : (int)Math.Floor(t * chunks);
            return Stops[Math.Clamp(i, 0, chunks - 1)];
        }

        return Min + (int)Math.Round(t * (Max - Min));
    }

    private float FillT() {
        if (Stops is { Length: > 1 }) {
            return StopIndex() / (float)(Stops.Length - 1);
        }

        return Max == Min ? 0 : (Value - Min) / (float)(Max - Min);
    }

    private int StopIndex() {
        if (Stops is not { Length: > 0 }) {
            return 0;
        }

        var i = Array.IndexOf(Stops, Value);
        return i < 0 ? 0 : i;
    }

    private bool ShowsValue => ShowPercent || FormatValue is not null;

    private Rectangle BarRect() {
        var boxW = Math.Min(280, Bounds.Width);
        var valueW = ShowTicks ? 0 : (ShowsValue ? 64 : 0);
        var width = Math.Max(40, boxW - valueW);
        var left = Bounds.Right - boxW;
        var y = ShowTicks ? Bounds.Y + 12 : Bounds.Y + (Bounds.Height - 10) / 2;
        return new Rectangle(left, y, width, 10);
    }
}
