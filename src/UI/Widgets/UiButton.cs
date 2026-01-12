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

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (!Visible) {
            _hover = false;
            _pressed = false;
            return;
        }

        _hover = Bounds.Contains(input.DesignPosition);
        var down = _hover && input.PrimaryDown && CanActivate;
        if (_pressed && !input.PrimaryDown && _hover && CanActivate) {
            Clicked?.Invoke();
        }

        if (ActivateOnConfirm && Focused && CanActivate && input.ConfirmPressed(previousInput) && !input.PrimaryDown) {
            Clicked?.Invoke();
        }

        _pressed = down;
    }

    public override void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        var state = UiControlTint.Resolve(Locked, Disabled, _pressed, _hover);
        var tint = UiControlTint.For(state);
        var atlas = context.MenuContent?.Buttons;
        var usedAtlas = UseAtlas
            && atlas is { Texture: not null }
            && atlas.TryGet("normal", out var frame)
            && Bounds.Width == frame.Source.Width
            && Bounds.Height == frame.Source.Height;
        if (usedAtlas) {
            atlas!.Draw(context.SpriteBatch, "normal", Bounds, tint);
        } else {
            UiDraw.Fill(context, Bounds, UiControlTint.Multiply(UiTheme.BgRaised, tint));
        }

        if (GlowOnHover && _hover && CanActivate) {
            UiDraw.OrangeEdge(context, Bounds);
        } else if (Focused || Selected) {
            UiDraw.OrangeEdge(context, Bounds);
        } else if (!usedAtlas) {
            UiDraw.Border(context, Bounds, Locked ? UiTheme.Red : _hover ? UiTheme.Orange : UiTheme.Border);
        }

        if (!string.IsNullOrEmpty(Text)) {
            var textColor = Locked
                ? UiTheme.Red
                : Disabled
                    ? UiTheme.TextMuted
                    : _hover || Focused || Selected
                        ? UiTheme.Orange
                        : UiTheme.Text;
            UiDraw.TextCentered(context, Text, Bounds, textColor, Style == UiButtonStyle.Compact ? UiType.Body : UiType.Label);
        }

        if (Locked && context.MenuContent?.TryGet("lockedLock", out var padlock) == true) {
            context.SpriteBatch.Draw(padlock, new Rectangle(Bounds.Right - 44, Bounds.Y + 10, 28, 28), Color.White);
        } else if (Locked) {
            UiDraw.Padlock(context, new Rectangle(Bounds.Right - 40, Bounds.Y + 12, 24, 28), UiTheme.Red);
        }
    }
}
