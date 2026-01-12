using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiTextField : UiElement, IUiFocusTarget {
    private const float FontScale = UiType.Caption;
    private const int PadX = 10;
    private const int PadY = 8;

    private readonly TextEditBuffer _edit = new() { MaxLength = 48 };
    private readonly TextEditPoller _poller = new();
    private bool _dragging;
    private float _lastMenuTime = -1f;

    public Rectangle Bounds { get; set; }

    public string Text {
        get => _edit.Text;
        set => _edit.SetText(value ?? "");
    }

    public string Placeholder { get; set; } = "";

    public int MaxLength {
        get => _edit.MaxLength;
        set => _edit.MaxLength = value;
    }

    public bool Focused { get; set; }
    public bool Hovered { get; private set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => Focused;
    public bool CaptureTextEdit => Focused;
    public bool DeferClipboardChords { get; set; }
    public bool HasSelection => _edit.HasSelection;
    public event Action<string>? Submitted;

    public void AcceptChar(char c) {
        if (!Focused) {
            return;
        }

        if (c is '\r' or '\n') {
            Submitted?.Invoke(Text);
            return;
        }

        if (char.IsControl(c)) {
            return;
        }

        _edit.Insert(c);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            Hovered = false;
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            return;
        }

        Hovered = Bounds.Contains(input.DesignPosition);
        if (Hovered || _dragging) {
            UiCursor.RequestText();
        }

        if (Hovered && input.PrimaryPressed(previousInput)) {
            Focused = true;
        }

        if (!Focused) {
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            return;
        }

        if (Hovered && input.DoubleClick) {
            _edit.SelectWordAt(CaretFromX(context, input.DesignPosition.X));
            _dragging = false;
        } else if (Hovered && input.PrimaryPressed(previousInput)) {
            var keys = Keyboard.GetState();
            var extend = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
            _edit.SetCaret(CaretFromX(context, input.DesignPosition.X), extend);
            _dragging = true;
        } else if (_dragging && input.PrimaryDown) {
            _edit.SetCaret(CaretFromX(context, input.DesignPosition.X), extend: true);
        } else if (!input.PrimaryDown) {
            _dragging = false;
        }

        var dt = _lastMenuTime < 0 ? 0f : Math.Max(0f, context.MenuTime - _lastMenuTime);
        _lastMenuTime = context.MenuTime;
        var keyboard = Keyboard.GetState();
        var names = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        foreach (var action in _poller.Poll(names, ctrl, shift, alt, dt)) {
            if (DeferClipboardChords && action is TextEditAction.Copy or TextEditAction.Cut or TextEditAction.SelectAll) {
                continue;
            }

            _edit.Apply(action);
        }
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        UiDraw.Fill(context, Bounds, UiTheme.BgRaised);
        if (Focused) {
            UiDraw.OrangeEdge(context, Bounds);
        } else if (Hovered) {
            UiDraw.Border(context, Bounds, UiTheme.Orange);
        } else {
            UiDraw.Border(context, Bounds, UiTheme.Border);
        }

        var empty = string.IsNullOrEmpty(_edit.Text);
        var shown = empty ? Placeholder : _edit.Text;
        var color = empty ? UiTheme.TextMuted : UiTheme.Text;
        var textOrigin = new Vector2(Bounds.X + PadX, Bounds.Y + PadY);
        if (Focused && _edit.HasSelection && !empty) {
            var x0 = textOrigin.X + UiDraw.Measure(context, _edit.Text[.._edit.SelectionStart], FontScale).X;
            var x1 = textOrigin.X + UiDraw.Measure(context, _edit.Text[..(_edit.SelectionStart + _edit.SelectionLength)], FontScale).X;
            var highlight = new Rectangle(
                (int)MathF.Round(Math.Min(x0, x1)),
                Bounds.Y + 6,
                Math.Max(2, (int)MathF.Round(Math.Abs(x1 - x0))),
                Bounds.Height - 12);
            UiDraw.Fill(context, highlight, UiTheme.OrangeGlow);
        }

        UiDraw.Text(context, shown, textOrigin, color, FontScale);
        if (Focused && (int)(context.MenuTime * 2) % 2 == 0) {
            var prefix = empty ? "" : _edit.Text[.._edit.Caret];
            var caretX = (int)MathF.Round(textOrigin.X + UiDraw.Measure(context, prefix, FontScale).X);
            UiDraw.Fill(context, new Rectangle(caretX, Bounds.Y + PadY, 2, 20), UiTheme.Orange);
        }
    }

    private int CaretFromX(UiContext context, int x) {
        var local = x - (Bounds.X + PadX);
        if (local <= 0 || _edit.Text.Length == 0) {
            return 0;
        }

        var best = 0;
        for (var i = 1; i <= _edit.Text.Length; i++) {
            var width = UiDraw.Measure(context, _edit.Text[..i], FontScale).X;
            if (width <= local) {
                best = i;
            } else {
                var prev = UiDraw.Measure(context, _edit.Text[..(i - 1)], FontScale).X;
                return local - prev < width - local ? i - 1 : i;
            }
        }

        return best;
    }
}
