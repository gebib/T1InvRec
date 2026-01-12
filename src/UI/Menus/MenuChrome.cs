using Microsoft.Xna.Framework;
using T1InvRec.Data.Localization;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Shared header: logo, page name (top-right), globe locale cycle.
/// </summary>
public static class MenuChrome {
    public static Rectangle GlobeBounds => new(1840, 16, 40, 40);

    public static void Draw(UiContext context, MenuHost host, string screenTitle, string footerHint) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiTheme.HeaderHeight), UiTheme.HeaderFill);
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, 2), UiTheme.Cyan);
        UiDraw.Fill(context, new Rectangle(0, UiTheme.HeaderHeight - 1, UiContext.DesignWidth, 1), UiTheme.Border * 0.5f);

        UiDraw.Text(context, host.T("ui.chrome.logo"), new Vector2(28, 8), UiTheme.Gold, UiType.Title);
        UiDraw.Text(context, host.T("ui.chrome.subtitle"), new Vector2(28, 40), UiTheme.Text, UiType.Small);

        if (!string.IsNullOrWhiteSpace(screenTitle)) {
            UiDraw.TextRight(context, screenTitle, new Vector2(1824, 22), UiTheme.TextMuted, UiType.Label);
        }

        DrawGlobe(context, host);
        if (context.MenuContent?.TryGet("studioLogo", out var logo) == true) {
            context.SpriteBatch.Draw(logo, new Rectangle(1760, 16, 40, 40), Color.White);
        }

        DrawFooter(context, host, footerHint);
    }

    public static void UpdateGlobe(UiContext context, MenuHost host, UiInputSnapshot input, UiInputSnapshot previous) {
        host.Globe.Bounds = GlobeBounds;
        host.Globe.Update(context, input, previous);
    }

    private static void DrawGlobe(UiContext context, MenuHost host) {
        var bounds = GlobeBounds;
        var hover = bounds.Contains(context.Pointer);
        var focused = host.Globe.Focused;
        UiDraw.Fill(context, bounds, UiTheme.BgRaised);
        if (hover || focused) {
            UiDraw.OrangeEdge(context, bounds);
        } else {
            UiDraw.Border(context, bounds, UiTheme.Cyan);
        }

        UiDraw.Globe(context, UiDraw.Inflate(bounds, -4, -4), hover || focused ? UiTheme.Orange : UiTheme.Cyan);
        var locale = LocaleCatalog.Find(UiLocalizationBridge.CurrentLocale);
        var label = locale?.NativeName ?? UiLocalizationBridge.CurrentLocale;
        var size = UiDraw.Measure(context, label, UiType.Caption);
        UiDraw.Text(context, label, new Vector2(bounds.X + (bounds.Width - size.X) * 0.5f, bounds.Bottom + 2), UiTheme.TextMuted, UiType.Caption);
    }

    private static void DrawFooter(UiContext context, MenuHost host, string footerHint) {
        var hideStatus = host.Prefs.HideServiceStatus;
        if (hideStatus && string.IsNullOrWhiteSpace(footerHint)) {
            return;
        }

        var y = UiContext.DesignHeight - UiTheme.FooterHeight;
        UiDraw.Fill(context, new Rectangle(0, y, UiContext.DesignWidth, UiTheme.FooterHeight), UiTheme.FooterFill);
        UiDraw.Fill(context, new Rectangle(0, y, UiContext.DesignWidth, 1), UiTheme.Border * 0.5f);
        if (!hideStatus) {
            var connected = host.Studio is { IsConnected: true };
            var line = string.IsNullOrWhiteSpace(host.StatusLine)
                ? host.T("ui.mp.backend_down")
                : host.StatusLine;
            UiDraw.Text(
                context,
                line,
                new Vector2(28, y + 16),
                connected ? UiTheme.Green : UiTheme.Red,
                UiType.Caption);
        }

        if (!string.IsNullOrWhiteSpace(footerHint)) {
            UiDraw.TextRight(context, footerHint, new Vector2(1892, y + 16), UiTheme.TextMuted, UiType.Caption);
        }
    }
}
