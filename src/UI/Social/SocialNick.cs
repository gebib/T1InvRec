using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Social;

/// <summary>
///     Clickable player callsign: cyan box on hover, orange when focused, left/right click or Confirm opens the social menu.
/// </summary>
public sealed class SocialNick : IUiFocusTarget {
    private readonly SocialChrome _social;

    public SocialNick(SocialChrome social) {
        _social = social;
    }

    public Rectangle Bounds { get; private set; }
    public string Name { get; private set; } = "";
    public int AccountId { get; private set; }
    public bool? Online { get; private set; }
    public bool Visible { get; private set; }
    public bool Focused { get; set; }
    public bool Hovered { get; private set; }
    public object? WheelScope { get; set; }

    public Rectangle FocusBounds => Bounds;
    public bool CanFocus => Visible;
    public bool CaptureHorizontalArrows => false;

    public void Bind(Rectangle bounds, string name, int accountId, bool? online, object? wheel = null) {
        Bounds = Pad(bounds);
        Name = name;
        AccountId = accountId;
        Online = online;
        Visible = Bounds.Width > 0 && Bounds.Height > 0 && !string.IsNullOrWhiteSpace(name);
        WheelScope = wheel;
        if (!Visible) {
            Hovered = false;
            Focused = false;
        }
    }

    public void Hide() {
        Visible = false;
        Hovered = false;
        Focused = false;
        Bounds = Rectangle.Empty;
        Name = "";
        AccountId = 0;
        Online = null;
    }

    public void Confirm() {
        if (!CanFocus) {
            return;
        }

        _social.TryOpenNick(new Point(Bounds.X + 4, Bounds.Y + 4), Name, AccountId > 0 ? AccountId : null, Online);
    }

    public void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (!Visible) {
            Hovered = false;
            return;
        }

        Hovered = input.PointerOver(Bounds);
        if (Hovered) {
            context?.PlayHoverSfx(this);
        }
        if (Hovered && (input.PrimaryPressed(previous) || input.SecondaryPressed(previous))) {
            Confirm();
        }
    }

    public void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        if (Focused) {
            UiDraw.Fill(context, Bounds, new Color(UiTheme.Orange.R, UiTheme.Orange.G, UiTheme.Orange.B, (byte)36));
            UiDraw.OrangeEdge(context, Bounds);
            return;
        }

        if (Hovered) {
            UiDraw.Fill(context, Bounds, new Color(UiTheme.Cyan.R, UiTheme.Cyan.G, UiTheme.Cyan.B, (byte)36));
            UiDraw.Border(context, Bounds, UiTheme.Cyan);
        }
    }

    public static Rectangle Pad(Rectangle bounds, int pad = 3) {
        if (bounds.Width <= 0 || bounds.Height <= 0) {
            return Rectangle.Empty;
        }

        return new Rectangle(bounds.X - pad, bounds.Y - pad, bounds.Width + pad * 2, bounds.Height + pad * 2);
    }

    public static bool TryNameBounds(
        UiContext context,
        Vector2 origin,
        string text,
        string? name,
        float scale,
        int lineHeight,
        out Rectangle bounds) {
        bounds = Rectangle.Empty;
        var shown = (name ?? "").Trim();
        if (shown.Length == 0 || string.IsNullOrEmpty(text)) {
            return false;
        }

        var idx = text.IndexOf(shown, StringComparison.Ordinal);
        if (idx < 0) {
            idx = text.IndexOf(shown, StringComparison.OrdinalIgnoreCase);
        }

        if (idx < 0) {
            return false;
        }

        var prefix = idx == 0 ? "" : text[..idx];
        var prefixW = prefix.Length == 0 ? 0 : (int)MathF.Ceiling(Measure(context, prefix, scale));
        var nameW = Math.Max(10, (int)MathF.Ceiling(Measure(context, text.Substring(idx, shown.Length), scale)));
        bounds = new Rectangle((int)origin.X + prefixW, (int)origin.Y, nameW, Math.Max(14, lineHeight));
        return true;
    }

    private static float Measure(UiContext? context, string text, float scale) {
        if (context is null) {
            return Math.Max(1, text.Length) * 8f * Math.Max(0.5f, scale);
        }

        return UiDraw.Measure(context, text, scale).X;
    }
}
