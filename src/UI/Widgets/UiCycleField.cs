using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Closed box uses the button atlas; click opens a real list drawn on the overlay layer.
/// </summary>
public sealed class UiCycleField : UiElement, IUiFocusTarget {
    private int _highlight;
    private Point _lastPointer;
    private bool _pointerPrimed;

    public static UiCycleField? Open { get; private set; }

    public Rectangle Bounds { get; set; }
    public string Label { get; set; } = "";
    public bool LabelAbove { get; set; }
    public IReadOnlyList<string> Options { get; set; } = [];
    public int Index { get; set; }
    public bool Disabled { get; set; }
    public bool Dimmed { get; set; }
    public bool Focused { get; set; }
    public bool Hovered { get; private set; }
    public string EmptyText { get; set; } = "";
    public Func<int, bool>? OptionAvailable { get; set; }
    public Func<int, Color>? Swatch { get; set; }
    public event Action<int>? Changed;

    public bool HasValue => Index >= 0 && Index < Options.Count;

    public string Value => HasValue ? Options[Index] : EmptyText;
    public Rectangle FocusBounds => ValueRect();
    public bool CanFocus => Visible && !Disabled;
    public bool CaptureHorizontalArrows => false;

    public static void CloseOpen() {
        Open = null;
    }

    public void OpenList() {
        if (Disabled || Options.Count == 0 || !Visible) {
            return;
        }

        Open = this;
        _highlight = HasValue ? Index : 0;
        _pointerPrimed = false;
        SkipUnavailable(1);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (ReferenceEquals(Open, this)) {
            Hovered = ValueRect().Contains(input.DesignPosition);
            return;
        }

        Hovered = ValueRect().Contains(input.DesignPosition);
        if (Disabled || Options.Count == 0 || !Visible) {
            return;
        }

        if (Hovered && input.PrimaryPressed(previousInput)) {
            OpenList();
        }

        if (Focused && input.ConfirmPressed(previousInput)) {
            OpenList();
        }
    }

    /// <summary>Returns true while this list is open so the rest of the page does not see the click / key.</summary>
    public bool UpdateOpen(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (!ReferenceEquals(Open, this)) {
            return false;
        }

        if (Options.Count == 0) {
            Open = null;
            return true;
        }

        _highlight = Math.Clamp(_highlight, 0, Options.Count - 1);
        var moved = !_pointerPrimed || input.DesignPosition != _lastPointer;
        _lastPointer = input.DesignPosition;
        _pointerPrimed = true;
        var keyed = input.DownPressed(previous) || input.UpPressed(previous)
                    || input.HomePressed(previous) || input.EndPressed(previous)
                    || input.PageDownPressed(previous) || input.PageUpPressed(previous);
        if (moved && !keyed) {
            for (var i = 0; i < Options.Count; i++) {
                if (ItemRect(i).Contains(input.DesignPosition) && OptionOk(i)) {
                    _highlight = i;
                    break;
                }
            }
        }

        if (input.DownPressed(previous) || input.PageDownPressed(previous)) {
            StepAvailable(1);
        } else if (input.UpPressed(previous) || input.PageUpPressed(previous)) {
            StepAvailable(-1);
        } else if (input.HomePressed(previous)) {
            _highlight = 0;
            SkipUnavailable(1);
        } else if (input.EndPressed(previous)) {
            _highlight = Options.Count - 1;
            SkipUnavailable(-1);
        }

        var commitClick = false;
        if (input.PrimaryPressed(previous) || input.DoubleClick) {
            for (var i = 0; i < Options.Count; i++) {
                if (!ItemRect(i).Contains(input.DesignPosition)) {
                    continue;
                }

                _highlight = i;
                commitClick = OptionOk(i);
                if (!commitClick) {
                    return true;
                }

                break;
            }
        }

        if (commitClick || input.ConfirmPressed(previous)) {
            if (OptionOk(_highlight)) {
                Index = _highlight;
                Changed?.Invoke(Index);
                Open = null;
            }

            return true;
        }

        if (input.LeftPressed(previous) || input.RightPressed(previous)) {
            Open = null;
            return false;
        }

        if (input.PrimaryPressed(previous) && !ValueRect().Contains(input.DesignPosition)) {
            Open = null;
        }

        return true;
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        if (!string.IsNullOrEmpty(Label)) {
            if (LabelAbove) {
                UiDraw.Text(context, Label, new Vector2(Bounds.X, Bounds.Y - 26), UiTheme.Orange, UiType.Body);
            } else {
                UiDraw.Text(context, Label, new Vector2(Bounds.X, Bounds.Y + 8), UiTheme.Text, UiType.Body);
            }
        }

        DrawBox(context, ValueRect(), Index, Value, Disabled, Hovered || Focused || ReferenceEquals(Open, this), Dimmed);
        if (Focused && !ReferenceEquals(Open, this)) {
            UiDraw.OrangeEdge(context, ValueRect());
        }
    }

    public void DrawOpen(UiContext context) {
        if (!ReferenceEquals(Open, this) || Options.Count == 0) {
            return;
        }

        var mouse = context.Pointer;
        for (var i = 0; i < Options.Count; i++) {
            var row = ItemRect(i);
            var available = OptionOk(i);
            var hover = row.Contains(mouse) && available;
            DrawBox(context, row, i, Options[i], !available, hover || i == _highlight, dimmed: false);
        }
    }

    public Rectangle ValueRect() {
        if (LabelAbove || string.IsNullOrEmpty(Label)) {
            return Bounds;
        }

        var width = Math.Min(280, Bounds.Width);
        return new Rectangle(Bounds.Right - width, Bounds.Y, width, Bounds.Height);
    }

    private void StepAvailable(int delta) {
        var start = _highlight;
        for (var n = 0; n < Options.Count; n++) {
            var next = start + delta * (n + 1);
            if (next < 0 || next >= Options.Count) {
                return;
            }

            if (OptionOk(next)) {
                _highlight = next;
                return;
            }
        }
    }

    private void MoveHighlight(int delta) {
        for (var n = 0; n < Options.Count; n++) {
            _highlight = (_highlight + delta + Options.Count) % Options.Count;
            if (OptionOk(_highlight)) {
                return;
            }
        }
    }

    private void SkipUnavailable(int delta) {
        if (OptionOk(_highlight)) {
            return;
        }

        MoveHighlight(delta);
    }

    private bool OptionOk(int index) {
        return index >= 0 && index < Options.Count && (OptionAvailable is null || OptionAvailable(index));
    }

    private Rectangle ItemRect(int index) {
        var box = ValueRect();
        var total = Options.Count * box.Height;
        var openDown = box.Bottom + total <= UiContext.DesignHeight - 48;
        var y = openDown ? box.Bottom + index * box.Height : box.Y - (Options.Count - index) * box.Height;
        return new Rectangle(box.X, y, box.Width, box.Height);
    }

    private void DrawBox(UiContext context, Rectangle box, int optionIndex, string text, bool disabled, bool hover, bool dimmed) {
        var atlas = context.MenuContent?.Buttons;
        var frame = disabled ? "disabled" : hover ? "hover" : "normal";
        var usedAtlas = !dimmed && atlas is { Texture: not null } && atlas.TryGet(frame, out _);
        if (usedAtlas) {
            atlas!.Draw(context.SpriteBatch, frame, box);
        } else if (dimmed) {
            UiDraw.Fill(context, box, hover ? new Color(16, 22, 34) : new Color(10, 14, 22));
            UiDraw.Border(context, box, hover ? new Color(48, 58, 72) : new Color(28, 36, 48, 90));
        } else {
            UiDraw.Fill(context, box, UiTheme.BgRaised);
            UiDraw.Border(context, box, disabled ? UiTheme.TextMuted : hover ? UiTheme.Orange : UiTheme.Border);
        }

        if (Swatch is not null && optionIndex >= 0 && optionIndex < Options.Count) {
            var swatch = Swatch(optionIndex);
            if (disabled || dimmed) {
                swatch = new Color((byte)(swatch.R / 3), (byte)(swatch.G / 3), (byte)(swatch.B / 3));
            }

            var size = Math.Min(28, Math.Min(box.Width, box.Height) - 10);
            var sq = new Rectangle(box.X + (box.Width - size) / 2, box.Y + (box.Height - size) / 2, size, size);
            UiDraw.Fill(context, sq, swatch);
            UiDraw.Border(context, sq, disabled || dimmed ? UiTheme.TextMuted : hover ? UiTheme.Orange : UiTheme.Border);
            return;
        }

        var color = dimmed
            ? hover ? new Color(150, 158, 170) : new Color(68, 76, 88)
            : disabled ? UiTheme.TextMuted : hover ? UiTheme.Orange : UiTheme.Text;
        UiDraw.TextCentered(context, text, box, color, UiType.Small);
    }
}
