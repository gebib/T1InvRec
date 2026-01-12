using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.Screens;

/// <summary>
///     View-mode chrome drawn by the client shell (not a navigable menu screen).
/// </summary>
public static class ShellOverlays {
    public static void DrawLoading(UiContext context, string message) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), Color.Black);
        var text = string.IsNullOrWhiteSpace(message)
            ? UiLocalizationBridge.Get("ui.loading.default")
            : message;
        UiDraw.TextCentered(context, text, new Rectangle(0, UiContext.DesignHeight / 2 - 20, UiContext.DesignWidth, 40), Color.White, UiType.Display);
    }

    public static void DrawPause(UiContext context) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), new Color(0, 0, 0, 140));
        UiDraw.TextCentered(
            context,
            UiLocalizationBridge.Get("ui.hud.pause"),
            new Rectangle(0, 500, UiContext.DesignWidth, 40),
            Color.White,
            UiType.Display);
    }

    public static void DrawGameplayPlaceholder(UiContext context) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), new Color(18, 22, 28));
        UiDraw.TextCentered(context, "Gameplay", new Rectangle(0, 480, UiContext.DesignWidth, 40), new Color(154, 165, 206), UiType.Title);
    }
}
