using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public sealed class UiTextField : UiElement, IUiFocusTarget {
    private const float FontScale = UiType.Caption;
    private const int PadX = 10;

    private readonly TextEditBuffer _edit = new() { MaxLength = 48 };
    private readonly TextEditPoller _poller = new();
    private bool _dragging;
    private bool _focused;
    private bool _gateChars;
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

    public bool Focused {
        get => _focused;
        set {
            _focused = value;
            if (!value) {
                Editing = false;
                PointerLocked = false;
                if (ReferenceEquals(TypeTarget, this) && !Hovered) {
                    TypeTarget = null;
                }
            } else if (TypeTarget is not { Hovered: true }) {
                TypeTarget = this;
            }
        }
    }

    public bool Editing { get; private set; }
    public bool PointerLocked { get; private set; }
    public bool Hovered { get; private set; }
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => Editing;
    public bool CaptureVerticalArrows => Editing && PointerLocked;
    public bool CaptureTextEdit => Editing;
    public bool DeferClipboardChords { get; set; }
    public bool HasSelection => _edit.HasSelection;
    public bool CanTypeToEdit => Visible && Focused;
    public static UiTextField? TypeTarget { get; private set; }
    public event Action<string>? Submitted;

    public void BeginEdit() {
        BeginEdit(gateChars: true);
    }

    public void BeginEdit(bool gateChars) {
        BeginEdit(gateChars, pointerLocked: false);
    }

    public void BeginEdit(bool gateChars, bool pointerLocked) {
        Focused = true;
        Editing = true;
        PointerLocked = pointerLocked;
        _gateChars = gateChars;
        TypeTarget = this;
    }

    public void EndEdit() {
        Editing = false;
        PointerLocked = false;
        _dragging = false;
        _poller.Reset();
    }

    public void AcceptChar(char c) {
        if (c is '\r' or '\n') {
            if (Editing) {
                Submitted?.Invoke(Text);
            }

            return;
        }

        if (char.IsControl(c) || !IsTypable(c)) {
            return;
        }

        if (!Editing) {
            if (!CanTypeToEdit) {
                return;
            }

            BeginEdit(gateChars: false);
        } else if (_gateChars) {
            return;
        }

        _edit.Insert(c);
    }

    public static bool IsTypable(char c) {
        return !char.IsControl(c);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            Hovered = false;
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            if (ReferenceEquals(TypeTarget, this)) {
                TypeTarget = null;
            }

            return;
        }

        _gateChars = false;
        Hovered = input.PointerOver(Bounds);
        RememberTypeTarget();
        if ((Hovered && Editing) || _dragging || PointerLocked) {
            UiCursor.RequestText();
        }

        if (Editing && PointerLocked && input.PrimaryPressed(previousInput) && !Hovered) {
            EndEdit();
        }

        if (Hovered && input.PrimaryPressed(previousInput)) {
            BeginEdit(gateChars: true, pointerLocked: true);
        } else if (Focused && !Editing && BeginEditPressed(input, previousInput)) {
            BeginEdit();
        } else if (!Editing && CanTypeToEdit && TryBeginEditFromKeys(input, previousInput, context)) {
            BeginEdit(gateChars: false);
        }

        if (!Editing) {
            _dragging = false;
            _poller.Reset();
            _lastMenuTime = context.MenuTime;
            return;
        }

        if (Hovered && input.DoubleClick) {
            _edit.SelectWordAt(CaretFromX(context, input.DesignPosition.X));
            _dragging = false;
        } else if (Hovered && input.PrimaryPressed(previousInput)) {
            var keys = DeviceInput.Keyboard();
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
        var keyboard = DeviceInput.Keyboard();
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
        UiDraw.FieldChrome(context, Bounds, Focused || Editing, Hovered);

        var empty = string.IsNullOrEmpty(_edit.Text);
        var shown = empty ? Placeholder : _edit.Text;
        var color = empty ? UiTheme.TextMuted : UiTheme.Text;
        var size = UiDraw.Measure(context, shown, FontScale);
        var glyphH = UiTypeface.LineBox(FontScale, shown);
        var textOrigin = AlignFieldText(Bounds, size.X, glyphH, centerX: false);
        float inkTop = 0f, inkBottom = glyphH;
        context.Typeface?.InkVertical(FontScale, shown, out inkTop, out inkBottom);
        textOrigin.Y = MathF.Round(UiDraw.AlignInk(textOrigin.Y, glyphH, inkTop, inkBottom));
        if (Editing && _edit.HasSelection && !empty) {
            var x0 = textOrigin.X + UiDraw.Measure(context, _edit.Text[.._edit.SelectionStart], FontScale).X;
            var x1 = textOrigin.X + UiDraw.Measure(context, _edit.Text[..(_edit.SelectionStart + _edit.SelectionLength)], FontScale).X;
            UiDraw.TextSelection(context, UiDraw.TextSelectSpan(x0, x1, textOrigin.Y, glyphH, inkTop, inkBottom));
        }

        UiDraw.Text(context, shown, textOrigin, color, FontScale);
        if (Editing && _edit.HasSelection && !empty) {
            var slice = _edit.Text.Substring(_edit.SelectionStart, _edit.SelectionLength);
            var x0 = textOrigin.X + UiDraw.Measure(context, _edit.Text[.._edit.SelectionStart], FontScale).X;
            UiDraw.Text(context, slice, new Vector2(x0, textOrigin.Y), UiTheme.TextSelectInk, FontScale);
        }
        if (Editing && (int)(context.MenuTime * 2) % 2 == 0) {
            var prefix = empty ? "" : _edit.Text[.._edit.Caret];
            var caretX = (int)MathF.Round((empty ? Bounds.X + PadX : textOrigin.X) + UiDraw.Measure(context, prefix, FontScale).X);
            UiDraw.Caret(context, UiDraw.CaretSpan(caretX, 2, textOrigin.Y, glyphH, inkTop, inkBottom));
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

    public static Vector2 AlignFieldText(Rectangle bounds, float textWidth, float glyphHeight, bool centerX) {
        var inner = new Rectangle(bounds.X + 1, bounds.Y + 1, Math.Max(0, bounds.Width - 2), Math.Max(0, bounds.Height - 2));
        var x = centerX
            ? inner.X + (inner.Width - textWidth) * 0.5f
            : inner.X + PadX - 1;
        var y = inner.Y + (inner.Height - glyphHeight) * 0.5f;
        return new Vector2(MathF.Round(x), MathF.Round(y));
    }

    public static bool BeginEditPressed(UiInputSnapshot input, UiInputSnapshot previous) {
        return input.ConfirmPressed(previous) || input.EditCellPressed(previous);
    }

    private void RememberTypeTarget() {
        if (Editing || Focused) {
            TypeTarget = this;
            return;
        }

        if (ReferenceEquals(TypeTarget, this)) {
            TypeTarget = null;
        }
    }

    private static bool TryBeginEditFromKeys(UiInputSnapshot input, UiInputSnapshot previous, UiContext context) {
        _ = input;
        _ = previous;
        _ = context;
        var keyboard = DeviceInput.Keyboard();
        var names = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var action = TextEditMap.Match(names, ctrl, shift, alt);
        return action is not null && TextEditMap.Mutates(action.Value);
    }
}
