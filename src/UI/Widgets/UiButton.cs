using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

public enum UiButtonStyle {
    Menu,
    Compact,
    Footer
}

public sealed class UiButton : UiElement, IUiFocusTarget {
    private bool _hover;
    private bool _pressed;
    private bool _mousePressed;
    private Rectangle _bounds;
    private Rectangle _fitSlot;
    private bool _fitPinned;

    public Rectangle Bounds {
        get => _bounds;
        set {
            _bounds = value;
            if (!_fitPinned && value.Width > 0 && value.Height > 0) {
                _fitSlot = value;
                _fitPinned = true;
            }
        }
    }

    public Rectangle FitSlot => _fitPinned ? _fitSlot : _bounds;
    public string Text { get; set; } = string.Empty;
    public string Hint { get; set; } = "";
    public bool Selected { get; set; }
    public bool Locked { get; set; }
    public bool Disabled { get; set; }
    public bool Focused { get; set; }
    public bool UseAtlas { get; set; } = true;
    public bool DrawFrame { get; set; } = true;
    public bool GlowOnHover { get; set; }
    public bool ActivateOnConfirm { get; set; } = true;
    public UiButtonStyle Style { get; set; } = UiButtonStyle.Menu;
    public event Action? Clicked;

    public bool CanActivate => Visible && !Locked && !Disabled;
    public bool Hovered => _hover;
    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible && !Disabled;
    public bool CaptureHorizontalArrows => false;
    public object? WheelScope { get; set; }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            _hover = false;
            _pressed = false;
            _mousePressed = false;
            return;
        }

        var wasHover = _hover;
        _hover = input.PointerOver(Bounds);
        if (_hover && !wasHover && CanActivate) {
            context.PlayMenuSfx?.Invoke("ui_hover");
        }

        var mouseDown = _hover && input.PrimaryDown && CanActivate;
        var keyDown = Focused && input.ConfirmDown && CanActivate;
        if (_mousePressed && !input.PrimaryDown && _hover && CanActivate) {
            context.PlayMenuSfx?.Invoke("click");
            Clicked?.Invoke();
        }

        if (ActivateOnConfirm && Focused && CanActivate && input.ActivatePressed(previousInput) && !input.PrimaryDown) {
            context.PlayMenuSfx?.Invoke("click");
            Clicked?.Invoke();
        }

        _mousePressed = mouseDown;
        _pressed = mouseDown || keyDown;
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        var hot = _hover || Focused;
        var state = UiControlTint.Resolve(Locked, Disabled, _pressed, _hover, Focused);
        if (!DrawFrame) {
            if (!string.IsNullOrEmpty(Text)) {
                UiDraw.TextCentered(context, Text, Bounds, hot ? UiTheme.CyanSoft : UiTheme.Text, Style == UiButtonStyle.Compact ? UiType.Body : UiType.Label);
            }

            return;
        }

        var native = UseAtlas
            && context.MenuContent?.Buttons is { Texture: not null } atlas
            && atlas.TryGet("normal", out var frame)
            && Bounds.Width == frame.Source.Width
            && Bounds.Height == frame.Source.Height;
        if (Selected && !native) {
            UiDraw.Fill(context, Bounds, UiTheme.TabOn);
            UiDraw.Border(context, Bounds, UiTheme.TabOn);
        } else if (UseAtlas) {
            UiMenuFrame.Button(context, Bounds, state);
        } else {
            UiDraw.Fill(context, Bounds, UiControlTint.Multiply(UiTheme.BgRaised, UiControlTint.For(state)));
            if ((GlowOnHover && hot && CanActivate) || Selected) {
                UiDraw.OrangeEdge(context, Bounds);
            } else {
                UiDraw.Border(context, Bounds, Locked ? UiTheme.Red : hot ? UiTheme.Cyan : UiTheme.Border);
            }
        }

        if (Selected && native) {
            UiDraw.OrangeEdge(context, Bounds);
        } else if (GlowOnHover && hot && CanActivate && UseAtlas && !native) {
            UiDraw.OrangeEdge(context, Bounds);
        }

        if (!string.IsNullOrEmpty(Text)) {
            var textColor = Locked
                ? UiTheme.Red
                : Disabled
                    ? UiTheme.TextMuted
                    : Selected && !native
                        ? UiTheme.Ink
                        : hot
                            ? UiTheme.CyanSoft
                            : UiTheme.Text;
            UiDraw.TextCentered(context, Text, Bounds, textColor, Style == UiButtonStyle.Compact ? UiType.Body : UiType.Label);
        }

        if (Locked && context.MenuContent?.TryGet("lockedLock", out var padlock) == true) {
            context.SpriteBatch.Draw(padlock, new Rectangle(Bounds.Right - 44, Bounds.Y + 10, 28, 28), Color.White);
        } else if (Locked) {
            UiDraw.Padlock(context, new Rectangle(Bounds.Right - 40, Bounds.Y + 12, 24, 28), UiTheme.Red);
        }
    }

    public static string AtlasFrameName(UiControlState state) {
        return UiMenuFrame.ButtonFrameName(state);
    }
}
