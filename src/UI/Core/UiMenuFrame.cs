using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Shared menu chrome: tiled panel slices at 1:1, and button atlas frames for dropdown rows.
/// </summary>
public static class UiMenuFrame {
    public static string ButtonFrameName(UiControlState state) {
        return state switch {
            UiControlState.Locked => "locked",
            UiControlState.Disabled => "disabled",
            UiControlState.Active => "pressed",
            UiControlState.Hover => "hover",
            _ => "normal"
        };
    }

    /// <summary>
    ///     Fill <paramref name="dest"/> with 1:1 crops of the panel atlas (no stretch).
    /// </summary>
    public static void Panel(UiContext context, Rectangle dest) {
        dest = UiSnap.Rect(dest);
        var atlas = context.MenuContent?.Panels;
        if (atlas is { Texture: not null } && atlas.TryGet("panel", out var frame)) {
            Tile(context.SpriteBatch, atlas.Texture, frame.Source, dest);
            return;
        }

        UiDraw.Fill(context, dest, UiTheme.PanelSolid);
        UiDraw.Border(context, dest, UiTheme.Border);
    }

    /// <summary>
    ///     Dropdown / compact control face. Cycle fields already blit the button atlas into non-native
    ///     boxes; locale rows follow that same swap so hover/pressed/disabled match keyboard highlight.
    /// </summary>
    public static void Button(UiContext context, Rectangle dest, UiControlState state, bool dimmed = false) {
        dest = UiSnap.Rect(dest);
        var atlas = context.MenuContent?.Buttons;
        var frameName = ButtonFrameName(state);
        if (!dimmed && atlas is { Texture: not null } && atlas.TryGet(frameName, out _)) {
            atlas.Draw(context.SpriteBatch, frameName, dest);
            return;
        }

        if (dimmed) {
            var hover = state == UiControlState.Hover || state == UiControlState.Active;
            UiDraw.Fill(context, dest, hover ? UiTheme.BgRaised : UiTheme.Bg);
            UiDraw.Border(context, dest, hover ? UiTheme.Border : new Color(UiTheme.Border.R, UiTheme.Border.G, UiTheme.Border.B, (byte)90));
            return;
        }

        var hoverFallback = state is UiControlState.Hover or UiControlState.Active;
        UiDraw.Fill(context, dest, UiTheme.BgRaised);
        UiDraw.Border(
            context,
            dest,
            state == UiControlState.Disabled ? UiTheme.TextMuted : hoverFallback ? UiTheme.Cyan : UiTheme.Border);
    }

    private static void Tile(SpriteBatch spriteBatch, Texture2D texture, Rectangle source, Rectangle dest) {
        for (var y = 0; y < dest.Height;) {
            var h = Math.Min(source.Height, dest.Height - y);
            for (var x = 0; x < dest.Width;) {
                var w = Math.Min(source.Width, dest.Width - x);
                spriteBatch.Draw(
                    texture,
                    new Rectangle(dest.X + x, dest.Y + y, w, h),
                    new Rectangle(source.X, source.Y, w, h),
                    Color.White);
                x += w;
            }

            y += h;
        }
    }
}
