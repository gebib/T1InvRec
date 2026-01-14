using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

/// <summary>
///     Color multiply for non-atlas chrome, and for the idle atlas frame when a named
///     state frame is missing. Atlas buttons with hover/pressed/disabled/locked frames
///     swap art instead of tinting.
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

    public static UiControlState Resolve(bool locked, bool disabled, bool pressed, bool hover, bool focused = false) {
        if (locked) {
            return UiControlState.Locked;
        }

        if (disabled) {
            return UiControlState.Disabled;
        }

        if (pressed) {
            return UiControlState.Active;
        }

        if (hover || focused) {
            return UiControlState.Hover;
        }

        return UiControlState.Default;
    }
}
