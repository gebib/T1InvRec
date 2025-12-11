using Microsoft.Xna.Framework;
using T1InvRec.Data.Layout;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.Screens;

/// <summary>
///     View-mode chrome drawn by the client shell (not a navigable menu screen).
/// </summary>
public static class ShellOverlays {
    public static void DrawLoading(UiContext context, string message) {
        context.SpriteBatch.Draw(
            context.Pixel,
            new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight),
            Color.Black);

        var text = string.IsNullOrWhiteSpace(message)
            ? UiLocalizationBridge.Get("ui.loading.default")
            : message;
        DrawCentered(context, text, UiContext.DesignHeight * 0.5f, Color.White, 1.2f);
    }

    public static void DrawPause(UiContext context) {
        context.SpriteBatch.Draw(
            context.Pixel,
            new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight),
            new Color(0, 0, 0, 140));
        DrawCentered(context, UiLocalizationBridge.Get("ui.hud.pause"), 500f, Color.White, 1.4f);
    }

    public static void DrawGameplayPlaceholder(UiContext context) {
        context.SpriteBatch.Draw(
            context.Pixel,
            new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight),
            new Color(18, 22, 28));
        DrawCentered(context, "Gameplay", 480f, new Color(154, 165, 206), 1.1f);
    }

    private static void DrawCentered(UiContext context, string text, float y, Color color, float scale) {
        var size = SpriteFontText.Measure(context.Font, text, scale);
        var position = new Vector2((LetterboxMath.DesignWidth - size.X) * 0.5f, y);
        SpriteFontText.Draw(context.SpriteBatch, context.Font, text, position, color, scale);
    }
}
