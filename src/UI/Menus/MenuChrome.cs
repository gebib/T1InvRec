using Microsoft.Xna.Framework;
using T1InvRec.Data.Localization;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Shared header: brand wordmark, untranslated studio lockup, flag language dropdown.
/// </summary>
public static class MenuChrome {
    public static Rectangle GlobeBounds => new(1840, 16, 40, 40);

    public static void Draw(UiContext context, MenuHost host, string screenTitle, string footerHint) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiTheme.HeaderHeight), UiTheme.HeaderFill);
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, 2), UiTheme.Cyan);
        UiDraw.Fill(context, new Rectangle(0, UiTheme.HeaderHeight - 1, UiContext.DesignWidth, 1), UiTheme.Border * 0.5f);

        UiDraw.Text(context, UiBrand.Wordmark, new Vector2(28, 8), UiTheme.Gold, UiType.Title);
        UiDraw.Text(context, UiBrand.Tagline, new Vector2(28, 40), UiTheme.Text, UiType.Small);

        UiDraw.TextRight(context, UiBrand.Studio, new Vector2(1824, 10), UiTheme.Gold, UiType.Caption);
        if (!string.IsNullOrWhiteSpace(screenTitle)) {
            UiDraw.TextRight(context, screenTitle, new Vector2(1824, 36), UiTheme.TextMuted, UiType.Small);
        }

        DrawGlobe(context, host);
        DrawFooter(context, host, footerHint);
    }

    public static void UpdateGlobe(UiContext context, MenuHost host, UiInputSnapshot input, UiInputSnapshot previous) {
        host.Globe.Bounds = GlobeBounds;
        host.Globe.Update(context, input, previous);
        var wheel = UiNav.Notches(input.WheelDelta);
        if (wheel == 0) {
            wheel = UiNav.Notches(input.HorizontalWheelDelta);
        }

        if (!host.LocalePicker.IsOpen && host.Globe.Hovered && wheel != 0) {
            host.LocalePicker.Toggle();
            var step = -UiNav.Notches(input.WheelDelta);
            if (step == 0) {
                step = UiNav.Notches(input.HorizontalWheelDelta);
            }

            host.LocalePicker.Nudge(step);
        }
    }

    private static void DrawGlobe(UiContext context, MenuHost host) {
        var bounds = GlobeBounds;
        var hover = host.Globe.Hovered || host.Globe.Focused || host.LocalePicker.IsOpen;
        UiDraw.Fill(context, bounds, hover ? UiControlTint.Multiply(UiTheme.BgRaised, UiControlTint.Hover) : UiTheme.BgRaised);
        if (hover) {
            UiDraw.OrangeEdge(context, bounds);
        } else {
            UiDraw.Border(context, bounds, UiTheme.Cyan);
        }

        var locale = LocaleCatalog.Find(UiLocalizationBridge.CurrentLocale)?.Code ?? UiLocalizationBridge.CurrentLocale;
        UiLocaleFlag.Draw(context, locale, bounds);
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
