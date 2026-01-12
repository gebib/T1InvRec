using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Multiplies a single source (atlas idle frame or 1×1 fill) by a state color.
///     Hover / pressed / disabled / locked are shader-equivalent Color tints at draw time.
/// </summary>
public static class UiControlTint {
    public static readonly Color Default = Color.White;
    public static readonly Color Hover = new(255, 214, 170);
    public static readonly Color Active = new(210, 210, 210);
    public static readonly Color Disabled = new(110, 118, 130);
    public static readonly Color Locked = new(255, 150, 150);

    public static Color Multiply(Color source, Color tint) {
        return new Color(
            (byte)(source.R * tint.R / 255),
            (byte)(source.G * tint.G / 255),
            (byte)(source.B * tint.B / 255),
            (byte)(source.A * tint.A / 255));
    }

    public static Color For(UiControlState state) {
        return state switch {
            UiControlState.Hover => Hover,
            UiControlState.Active => Active,
            UiControlState.Disabled => Disabled,
            UiControlState.Locked => Locked,
            _ => Default
        };
    }

    public static UiControlState Resolve(bool locked, bool disabled, bool pressed, bool hover) {
        if (locked) {
            return UiControlState.Locked;
        }

        if (disabled) {
            return UiControlState.Disabled;
        }

        if (pressed) {
            return UiControlState.Active;
        }

        if (hover) {
            return UiControlState.Hover;
        }

        return UiControlState.Default;
    }
}
