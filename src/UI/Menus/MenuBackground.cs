using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Opaque 1920×1080 floating menu plate. The full-window environment (still / later 3D) is drawn
///     behind this in Game1 and only shows in the client area around the plate.
/// </summary>
public static class MenuBackground {
    public static void Draw(UiContext context, float time, bool threeColumn = false) {
        _ = time;
        _ = threeColumn;
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), UiTheme.Bg);
        UiDraw.Scanlines(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), 4);
    }
}
