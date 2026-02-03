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

    public Rectangle Bounds { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Hint { get; set; } = "";
    public bool Selected { get; set; }
    public bool Locked { get; set; }
    public bool Disabled { get; set; }
    public bool Focused { get; set; }
    public bool UseAtlas { get; set; } = true;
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

        _hover = input.PointerOver(Bounds);
        var mouseDown = _hover && input.PrimaryDown && CanActivate;
        var keyDown = Focused && input.ConfirmDown && CanActivate;
        if (_mousePressed && !input.PrimaryDown && _hover && CanActivate) {
            Clicked?.Invoke();
        }

        if (ActivateOnConfirm && Focused && CanActivate && input.ActivatePressed(previousInput) && !input.PrimaryDown) {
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
        var tint = UiControlTint.For(state);
        var atlas = context.MenuContent?.Buttons;
        var frameName = AtlasFrameName(state);
        var usedAtlas = UseAtlas
            && atlas is { Texture: not null }
            && atlas.TryGet(frameName, out var frame)
            && Bounds.Width == frame.Source.Width
            && Bounds.Height == frame.Source.Height;
        if (!usedAtlas && UseAtlas && atlas is { Texture: not null } && atlas.TryGet("normal", out frame)) {
            usedAtlas = Bounds.Width == frame.Source.Width && Bounds.Height == frame.Source.Height;
            frameName = "normal";
        }

        if (usedAtlas) {
            var color = frameName == "normal" ? tint : Color.White;
            atlas!.Draw(context.SpriteBatch, frameName, Bounds, color);
        } else if (Selected) {
            UiDraw.Fill(context, Bounds, UiTheme.TabOn);
        } else {
            UiDraw.Fill(context, Bounds, UiControlTint.Multiply(UiTheme.BgRaised, tint));
        }

        if (Selected && !usedAtlas) {
            UiDraw.Border(context, Bounds, UiTheme.TabOn);
        } else if ((GlowOnHover && hot && CanActivate) || (Selected && usedAtlas)) {
            UiDraw.OrangeEdge(context, Bounds);
        } else if (!usedAtlas) {
            UiDraw.Border(context, Bounds, Locked ? UiTheme.Red : hot ? UiTheme.Cyan : UiTheme.Border);
        }

        if (!string.IsNullOrEmpty(Text)) {
            var textColor = Locked
                ? UiTheme.Red
                : Disabled
                    ? UiTheme.TextMuted
                    : Selected && !usedAtlas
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
