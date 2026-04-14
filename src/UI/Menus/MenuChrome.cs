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
    public static Rectangle FriendsBounds => new(1792, 16, 40, 40);

    public static bool HitsHeaderButton(Point point) {
        return GlobeBounds.Contains(point) || FriendsBounds.Contains(point);
    }

    public static void Draw(UiContext context, MenuHost host, string screenTitle, string footerHint) {
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiTheme.HeaderHeight), UiTheme.HeaderFill);
        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, 1), UiTheme.Cyan);
        UiDraw.Fill(context, new Rectangle(0, UiTheme.HeaderHeight - 1, UiContext.DesignWidth, 1), UiTheme.Border);

        UiDraw.Text(context, UiBrand.Wordmark, new Vector2(28, 8), UiTheme.Gold, UiType.Title);
        UiDraw.Text(context, UiBrand.Tagline, new Vector2(28, 40), UiTheme.TextMuted, UiType.Small);

        var lockupRight = FriendsBounds.X - 16;
        UiDraw.TextRight(context, UiBrand.Studio, new Vector2(lockupRight, 10), UiTheme.Text, UiType.Caption);
        if (!string.IsNullOrWhiteSpace(screenTitle)) {
            UiDraw.TextRight(context, screenTitle, new Vector2(lockupRight, 36), UiTheme.TextMuted, UiType.Small);
        }

        DrawFriends(context, host);
        DrawGlobe(context, host);
        DrawFooter(context, host, footerHint);
    }

    public static void UpdateGlobe(UiContext context, MenuHost host, UiInputSnapshot input, UiInputSnapshot previous) {
        if (host.ChromeFrame == host.FrameTick) {
            return;
        }

        host.ChromeFrame = host.FrameTick;
        host.Friends.Bounds = FriendsBounds;
        host.Friends.Update(context, input, previous);
        host.Globe.Bounds = GlobeBounds;
        host.Globe.Update(context, input, previous);
        if (!host.LocalePicker.IsOpen && GlobeBounds.Contains(input.DesignPosition)) {
            var step = UiNav.WheelSteps(input);
            if (step != 0) {
                host.LocalePicker.ApplyWheel(step);
            }
        }

        host.Social.Tick(context, input, previous);
        if (host.Social.WhisperVisible && !host.Social.OverlayOpen) {
            host.Social.UpdateWhisper(context, input, previous);
        }
    }

    private static void DrawFriends(UiContext context, MenuHost host) {
        var bounds = FriendsBounds;
        var hover = host.Friends.Hovered || host.Friends.Focused || host.Social.ListOpen;
        var color = hover ? UiTheme.Cyan : UiTheme.CyanSoft;
        var center = new Vector2(bounds.X + bounds.Width * 0.5f, bounds.Y + bounds.Height * 0.5f);
        UiDraw.SoftDisc(context, center, 15.5f, new Color(UiTheme.BgRaised.R, UiTheme.BgRaised.G, UiTheme.BgRaised.B, (byte)220));
        UiDraw.People(context, UiDraw.Inflate(bounds, -4, -4), color);
        UiDraw.CountBadge(context, bounds, host.Social.Session.UnreadTotal);
        DrawHeaderHit(context, bounds, host.Friends.Focused, host.Friends.Hovered || host.Social.ListOpen);
    }

    private static void DrawGlobe(UiContext context, MenuHost host) {
        var bounds = GlobeBounds;
        var hover = host.Globe.Hovered || host.Globe.Focused || host.LocalePicker.IsOpen;
        var color = hover ? UiTheme.Cyan : UiTheme.CyanSoft;
        var center = new Vector2(bounds.X + bounds.Width * 0.5f, bounds.Y + bounds.Height * 0.5f);
        UiDraw.SoftDisc(context, center, 15.5f, new Color(UiTheme.BgRaised.R, UiTheme.BgRaised.G, UiTheme.BgRaised.B, (byte)220));
        UiDraw.Globe(context, UiDraw.Inflate(bounds, -3, -3), color);
        var locale = LocaleCatalog.Find(UiLocalizationBridge.CurrentLocale)?.Code ?? UiLocalizationBridge.CurrentLocale;
        var flag = new Rectangle(bounds.Right - 20, bounds.Y - 1, 22, 15);
        UiLocaleFlag.Draw(context, locale, flag);
        DrawHeaderHit(context, bounds, host.Globe.Focused, host.Globe.Hovered || host.LocalePicker.IsOpen);
    }

    private static void DrawHeaderHit(UiContext context, Rectangle bounds, bool focused, bool hovered) {
        if (focused) {
            UiDraw.OrangeEdge(context, bounds);
            return;
        }

        if (hovered) {
            UiDraw.Border(context, bounds, UiTheme.Cyan);
        }
    }

    private static void DrawFooter(UiContext context, MenuHost host, string footerHint) {
        var hideStatus = host.Prefs.HideServiceStatus;
        if (hideStatus && string.IsNullOrWhiteSpace(footerHint)) {
            return;
        }

        var y = UiContext.DesignHeight - UiTheme.FooterHeight;
        UiDraw.Fill(context, new Rectangle(0, y, UiContext.DesignWidth, UiTheme.FooterHeight), UiTheme.FooterFill);
        UiDraw.Fill(context, new Rectangle(0, y, UiContext.DesignWidth, 1), UiTheme.Border);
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
