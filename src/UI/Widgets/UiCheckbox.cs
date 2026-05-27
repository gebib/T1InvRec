using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiCheckbox : UiElement, IUiFocusTarget {
    public Rectangle Bounds { get; set; }
    public string Label { get; set; } = "";
    public bool Checked { get; set; }
    public bool Compact { get; set; }
    public Color? Swatch { get; set; }
    public Color? LabelColor { get; set; }
    public Texture2D? Icon { get; set; }
    public bool Hovered { get; private set; }
    public bool Focused { get; set; }
    public Rectangle FocusBounds => _hit.Width > 0 ? _hit : EstimatedHit();
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => false;
    public event Action<bool>? Changed;

    private Rectangle _hit;

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            Hovered = false;
            return;
        }

        SyncHit(context);
        Hovered = input.PointerOver(FocusBounds);
        if (Hovered) {
            context?.PlayHoverSfx(this);
        }
        if ((Hovered && input.PrimaryPressed(previousInput))
            || (Focused && input.ActivatePressed(previousInput) && !input.PrimaryDown)) {
            Checked = !Checked;
            Changed?.Invoke(Checked);
        }
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        var unit = FocusBounds;
        if (Focused) {
            UiDraw.Fill(context, unit, new Color(UiTheme.Orange.R, UiTheme.Orange.G, UiTheme.Orange.B, (byte)36));
            UiDraw.OrangeEdge(context, unit);
        } else if (Hovered) {
            UiDraw.Fill(context, unit, new Color(UiTheme.Cyan.R, UiTheme.Cyan.G, UiTheme.Cyan.B, (byte)36));
            UiDraw.Border(context, unit, UiTheme.Cyan);
        }

        var size = BoxSize;
        var box = new Rectangle(Bounds.X, Bounds.Y + (Bounds.Height - size) / 2, size, size);
        var mark = Swatch ?? UiTheme.Orange;
        UiDraw.Fill(context, box, UiTheme.BgRaised);
        UiDraw.Border(context, box, Focused || Hovered ? UiTheme.Orange : UiTheme.Border);
        if (Checked) {
            var inset = Compact ? 4 : 6;
            UiDraw.Fill(context, UiDraw.Inflate(box, -inset, -inset), mark);
        }

        var x = box.Right + Gap;
        if (Icon is not null) {
            var icon = Compact ? 22 : 28;
            var dest = new Rectangle(x, Bounds.Y + (Bounds.Height - icon) / 2, icon, icon);
            UiDraw.Texture(context, Icon, dest);
            x = dest.Right + 6;
        }

        if (!string.IsNullOrEmpty(Label)) {
            var type = Compact ? UiType.Caption : UiType.Body;
            var y = Compact ? Bounds.Y + (Bounds.Height - 14) / 2 : Bounds.Y + 8;
            UiDraw.Text(context, Label, new Vector2(x, y), LabelColor ?? UiTheme.Text, type);
        }
    }

    public int ContentWidth(UiContext context) {
        var w = BoxSize;
        if (Icon is not null) {
            w += Gap + (Compact ? 22 : 28);
        }

        if (!string.IsNullOrEmpty(Label)) {
            var type = Compact ? UiType.Caption : UiType.Body;
            w += Gap + (int)MathF.Ceiling(UiDraw.Measure(context, Label, type).X);
        }

        return w;
    }

    public void SyncHit(UiContext context) {
        _hit = HitRect(ContentWidth(context));
    }

    private int BoxSize => Compact ? 18 : 28;
    private int Gap => Compact ? 6 : 12;

    private Rectangle HitRect(int width) {
        var size = BoxSize;
        var h = Math.Max(size, Math.Min(Math.Max(Bounds.Height, size), Compact ? 28 : 36));
        var y = Bounds.Height > 0 ? Bounds.Y + (Bounds.Height - h) / 2 : Bounds.Y;
        return PadHit(new Rectangle(Bounds.X, y, width, h));
    }

    private static Rectangle PadHit(Rectangle bounds) {
        const int pad = 3;
        return new Rectangle(bounds.X - pad, bounds.Y - pad, bounds.Width + pad * 2, bounds.Height + pad * 2);
    }

    private Rectangle EstimatedHit() {
        var w = BoxSize;
        if (Icon is not null) {
            w += Gap + (Compact ? 22 : 28);
        }

        if (!string.IsNullOrEmpty(Label)) {
            w += Gap + Math.Max(8, Label.Length * 8);
        }

        return HitRect(w);
    }
}
