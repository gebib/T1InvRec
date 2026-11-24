using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace T1InvRec.UI.Core;

/// <summary>
///     Primitive chrome matching the screenshot command-center look. Atlas frames are blitted on top where they exist.
///     Theme recipes (selection wash, field ring, hover plate) live here so widgets pass state, not colors.
/// </summary>
public static class UiDraw {
    public static Rectangle Inflate(Rectangle bounds, int dx, int dy) {
        return new Rectangle(bounds.X - dx, bounds.Y - dy, bounds.Width + dx * 2, bounds.Height + dy * 2);
    }

    public static void Texture(UiContext context, Texture2D texture, Rectangle dest, Color? tint = null) {
        context.SpriteBatch.Draw(texture, dest, tint ?? Color.White);
    }

    public static void Elbow(UiContext context, Point from, Point to, Color color, int thickness = 1) {
        var x = Math.Min(from.X, to.X);
        var w = Math.Abs(to.X - from.X) + thickness;
        var y = Math.Min(from.Y, to.Y);
        var h = Math.Abs(to.Y - from.Y) + thickness;
        Fill(context, new Rectangle(x, from.Y, w, thickness), color);
        Fill(context, new Rectangle(to.X, y, thickness, h), color);
    }

    public static void Fill(UiContext context, Rectangle bounds, Color color) {
        UiPixel.Fill(context.SpriteBatch, context.Pixel, bounds, color);
    }

    public const int ScrollWidth = 12;
    /// <summary>Inset from the panel’s right edge. Shared by in-match chat.</summary>
    public const int CodeScrollInset = 4;
    /// <summary>Lines moved per wheel notch on the code/terminal bar.</summary>
    public const int CodeScrollWheelLines = 3;

    public enum ScrollChrome {
        Menu,
        Code
    }

    /// <summary>How many line boxes fit in a pixel viewport. 0 when nothing can be shown.</summary>
    public static int VisibleRows(int heightPx, float lineHeight) {
        if (heightPx <= 0 || lineHeight < 1f) {
            return 0;
        }

        return (int)MathF.Floor(heightPx / lineHeight);
    }

    /// <summary>True when a vertical bar should exist. Same rule as a desktop list view.</summary>
    public static bool Overflows(int count, int visible) {
        return visible > 0 && count > visible;
    }

    /// <summary>Right-edge gutter reserved only while <see cref="Overflows"/>.</summary>
    public static int CodeScrollGutter(bool overflow) {
        return overflow ? ScrollWidth + CodeScrollInset : 0;
    }

    /// <summary>
    ///     Overflow bar. Drawn only when <paramref name="count"/> exceeds the viewport.
    /// </summary>
    public static bool VScroll(UiContext context, Rectangle track, int offset, int visible, int count, bool hot = false) {
        if (!TryScrollThumb(track, offset, visible, count, out var thumb)) {
            return false;
        }

        Fill(context, track, UiTheme.Alpha(UiTheme.Border, 110));
        var bar = Math.Min(4, Math.Max(2, track.Width - 2));
        var inner = new Rectangle(
            thumb.X + (track.Width - bar) / 2,
            thumb.Y + 1,
            bar,
            Math.Max(1, thumb.Height - 2));
        Fill(context, inner, hot ? UiTheme.Cyan : UiTheme.CyanSoft);
        return true;
    }

    /// <summary>
    ///     Debug-terminal overflow bar: navy track, no border, thin steel thumb.
    ///     Chat uses the same recipe so both bars look and drag the same.
    /// </summary>
    public static bool CodeScroll(
        UiContext context,
        Rectangle track,
        int offset,
        int visible,
        int count,
        bool dragging = false,
        Color? trackFill = null,
        Color? thumbFill = null) {
        if (!TryScrollThumb(track, offset, visible, count, out var thumb)) {
            return false;
        }

        Fill(context, track, trackFill ?? new Color((byte)10, (byte)16, (byte)22, (byte)230));
        var inner = new Rectangle(
            thumb.X + 3,
            thumb.Y + 2,
            Math.Max(1, thumb.Width - 6),
            Math.Max(1, thumb.Height - 4));
        Fill(context, inner, thumbFill ?? new Color((byte)42, (byte)58, (byte)72, dragging ? (byte)220 : (byte)140));
        return true;
    }

    public static Rectangle CodeScrollTrack(Rectangle panel, int logTop, int logBottom) {
        return new Rectangle(
            panel.Right - CodeScrollInset - ScrollWidth,
            logTop,
            ScrollWidth,
            Math.Max(1, logBottom - logTop));
    }

    /// <summary>
    ///     Click the thumb to drag, or click the track to jump, then drag. Returns the new offset.
    /// </summary>
    public static int ScrollByPointer(
        Rectangle track,
        int offset,
        int visible,
        int count,
        Point pointer,
        bool pointerLive,
        bool primaryDown,
        bool pressed,
        ref bool dragging,
        ref int grabY) {
        if (!TryScrollThumb(track, offset, visible, count, out var thumb)) {
            dragging = false;
            return offset;
        }

        var max = count - visible;
        if (dragging) {
            if (!primaryDown) {
                dragging = false;
                return offset;
            }

            return OffsetFromThumbTop(track, thumb.Height, pointer.Y - grabY, max);
        }

        if (!pointerLive || !pressed || !track.Contains(pointer)) {
            return offset;
        }

        if (thumb.Contains(pointer)) {
            dragging = true;
            grabY = pointer.Y - thumb.Y;
            return offset;
        }

        dragging = true;
        grabY = thumb.Height / 2;
        return OffsetFromThumbTop(track, thumb.Height, pointer.Y - grabY, max);
    }

    public static int OffsetFromThumbTop(Rectangle track, int thumbHeight, int thumbTop, int max) {
        var travel = Math.Max(1, track.Height - thumbHeight);
        var t = Math.Clamp((thumbTop - track.Y) / (float)travel, 0f, 1f);
        return (int)MathF.Round(t * Math.Max(0, max));
    }

    public static bool TryScrollThumb(Rectangle track, int offset, int visible, int count, out Rectangle thumb) {
        thumb = default;
        if (count <= visible || visible <= 0 || track.Width <= 0 || track.Height <= 0) {
            return false;
        }

        var thumbH = Math.Clamp((int)MathF.Round(track.Height * (visible / (float)count)), 16, track.Height);
        var max = count - visible;
        var t = Math.Clamp(offset / (float)Math.Max(1, max), 0f, 1f);
        var thumbY = track.Y + (int)MathF.Round((track.Height - thumbH) * t);
        thumb = new Rectangle(track.X, thumbY, track.Width, thumbH);
        return true;
    }

    public static Rectangle ScrollTrack(Rectangle content, int pad = 2) {
        return new Rectangle(
            content.Right - ScrollWidth - pad,
            content.Y + pad,
            ScrollWidth,
            Math.Max(1, content.Height - pad * 2));
    }

    public static void Border(UiContext context, Rectangle bounds, Color color, int thickness = 1) {
        UiPixel.Border(context.SpriteBatch, context.Pixel, bounds, color, thickness);
    }

    public static void Panel(UiContext context, Rectangle bounds, Color? fill = null, Color? border = null) {
        Fill(context, bounds, fill ?? UiTheme.Panel);
        Border(context, bounds, border ?? UiTheme.Border);
    }

    /// <summary>
    ///     Settings-style list row: raised fill, thin border, orange edge on select, cyan on hover.
    /// </summary>
    public static void TableRow(UiContext context, Rectangle bounds, bool selected, bool hovered = false) {
        Fill(context, bounds, UiTheme.BgRaised);
        if (selected) {
            OrangeEdge(context, bounds);
        } else if (hovered) {
            Border(context, bounds, UiTheme.Cyan);
        } else {
            Border(context, bounds, UiTheme.Border);
        }
    }

    /// <summary>
    ///     Idle / hover / focus ring for text fields. Color comes from <see cref="UiTheme"/>, not the widget.
    /// </summary>
    public static void FieldChrome(UiContext context, Rectangle bounds, bool focused, bool hovered) {
        if (focused) {
            OrangeEdge(context, bounds);
        } else if (hovered) {
            Border(context, bounds, UiTheme.Cyan);
        } else {
            Border(context, bounds, UiTheme.Border);
        }
    }

    /// <summary>
    ///     Hover/focus plate for clickable chrome (nicks, checkboxes). Change <see cref="UiTheme.HoverWash"/>
    ///     / <see cref="UiTheme.FocusWash"/> once; callers only pass state.
    /// </summary>
    public static void InteractiveWash(UiContext context, Rectangle bounds, bool focused, bool hovered) {
        if (focused) {
            Fill(context, bounds, UiTheme.FocusWash);
            OrangeEdge(context, bounds);
            return;
        }

        if (hovered) {
            Fill(context, bounds, UiTheme.HoverWash);
            Border(context, bounds, UiTheme.Cyan);
        }
    }

    /// <summary>
    ///     Latin probe with a cap (H) and a descender (g). Selection uses this ink, not the
    ///     selected slice, so "aaa" and "gag" share one line band like a CSS line box.
    /// </summary>
    public const string TextSelectProbe = "Hg";

    /// <summary>
    ///     Selected-glyph rectangle. Always at least 2×2 so a caret-width selection still shows.
    /// </summary>
    public static Rectangle GlyphSpan(float x0, float x1, float y, float height) {
        return new Rectangle(
            (int)MathF.Round(Math.Min(x0, x1)),
            (int)MathF.Round(y),
            Math.Max(2, (int)MathF.Round(Math.Abs(x1 - x0))),
            Math.Max(2, (int)MathF.Round(height)));
    }

    /// <summary>
    ///     CSS-style selection band: <paramref name="lineHeight"/> tall, centered on the font
    ///     ink so pad above caps equals pad below descenders. Ink is relative to the draw origin.
    /// </summary>
    public static void HighlightBand(float drawY, float lineHeight, float inkTop, float inkBottom, out float y, out float height) {
        height = Math.Max(2f, lineHeight);
        if (inkBottom <= inkTop) {
            y = drawY;
            return;
        }

        var inkMid = (inkTop + inkBottom) * 0.5f;
        y = drawY + inkMid - height * 0.5f;
    }

    /// <summary>Draw origin so glyph ink sits in the middle of a line slot of <paramref name="lineHeight"/>.</summary>
    public static float AlignInk(float slotY, float lineHeight, float inkTop, float inkBottom) {
        var inkMid = (inkTop + inkBottom) * 0.5f;
        return slotY + Math.Max(2f, lineHeight) * 0.5f - inkMid;
    }

    /// <summary>Selection rectangle using <see cref="HighlightBand"/>.</summary>
    public static Rectangle TextSelectSpan(float x0, float x1, float drawY, float lineHeight, float inkTop, float inkBottom) {
        HighlightBand(drawY, lineHeight, inkTop, inkBottom, out var y, out var height);
        return GlyphSpan(x0, x1, y, height);
    }

    /// <summary>Caret rectangle sharing <see cref="HighlightBand"/> with the selection wash.</summary>
    public static Rectangle CaretSpan(float x, int width, float drawY, float lineHeight, float inkTop, float inkBottom) {
        HighlightBand(drawY, lineHeight, inkTop, inkBottom, out var y, out var height);
        return new Rectangle(
            (int)MathF.Round(x),
            (int)MathF.Round(y),
            Math.Max(1, width),
            Math.Max(2, (int)MathF.Round(height)));
    }

    /// <summary>Ink top/bottom of <see cref="TextSelectProbe"/> relative to a draw origin of zero.</summary>
    public static void InkVertical(
        SpriteFontBase font,
        out float top,
        out float bottom,
        float characterSpacing = 0f,
        float lineSpacing = 0f,
        string? probe = null) {
        var sample = string.IsNullOrEmpty(probe) ? TextSelectProbe : probe;
        var bounds = font.TextBounds(sample, Vector2.Zero, scale: null, characterSpacing, lineSpacing);
        top = bounds.Y;
        bottom = bounds.Y2;
        if (bottom <= top) {
            top = 0f;
            bottom = font.LineHeight;
        }
    }

    /// <summary>Text-selection plate. Fill lives on <see cref="UiTheme.TextSelect"/>.</summary>
    public static void TextSelection(UiContext context, Rectangle bounds) {
        Fill(context, bounds, UiTheme.TextSelect);
    }

    /// <summary>Blinking caret. The color lives on <see cref="UiTheme.Caret"/>.</summary>
    public static void Caret(UiContext context, Rectangle bounds) {
        Fill(context, bounds, UiTheme.Caret);
    }

    /// <summary>
    ///     Coverage-AA polyline of straight segments. The stroke atlas is a tent filter, like glyph coverage.
    /// </summary>
    public static void StraightPoly(UiContext context, IReadOnlyList<Vector2> points, Color color, float thickness) {
        if (points.Count < 2) {
            return;
        }

        var core = Math.Max(1f, thickness);
        for (var i = 1; i < points.Count; i++) {
            Stroke(context, points[i - 1], points[i], color, core);
        }
    }

    public static void SmoothPoly(UiContext context, IReadOnlyList<Vector2> points, Color color, float thickness) {
        StraightPoly(context, points, color, thickness);
    }

    public static void Polyline(UiContext context, IReadOnlyList<Vector2> points, Color color, int thickness = 1, int dash = 0) {
        _ = dash;
        StraightPoly(context, points, color, Math.Max(1f, thickness));
    }

    public static void SoftDisc(UiContext context, Vector2 center, float radius, Color color) {
        var tex = UiCoverage.Disc(context.GraphicsDevice);
        var glow = new Color(color.R, color.G, color.B, (byte)Math.Clamp(color.A * 70 / 255, 0, 255));
        CoverageSprite(context, tex, center, radius * 2f + 4f, glow);
        CoverageSprite(context, tex, center, radius * 2f + 1.5f, color);
    }

    private static void Stroke(UiContext context, Vector2 a, Vector2 b, Color color, float thickness) {
        var d = b - a;
        var len = d.Length();
        if (len < 0.2f) {
            return;
        }

        var dir = d / len;
        var start = a - dir * 0.5f;
        var drawLen = len + 1f;
        var angle = MathF.Atan2(d.Y, d.X);
        var tex = UiCoverage.Stroke(context.GraphicsDevice);
        var destH = thickness + 1f;
        var origin = new Vector2(0f, tex.Height * 0.5f);
        var scale = new Vector2(drawLen / tex.Width, destH / tex.Height);
        context.SpriteBatch.Draw(tex, start, null, color, angle, origin, scale, SpriteEffects.None, 0f);
    }

    private static void CoverageSprite(UiContext context, Texture2D tex, Vector2 center, float destSize, Color color) {
        var origin = new Vector2(tex.Width * 0.5f, tex.Height * 0.5f);
        var scale = destSize / tex.Width;
        context.SpriteBatch.Draw(tex, center, null, color, 0f, origin, scale, SpriteEffects.None, 0f);
    }

    public static void CornerBrackets(UiContext context, Rectangle bounds, Color color, int arm = 18, int thickness = 1) {
        Fill(context, new Rectangle(bounds.X, bounds.Y, arm, thickness), color);
        Fill(context, new Rectangle(bounds.X, bounds.Y, thickness, arm), color);
        Fill(context, new Rectangle(bounds.Right - arm, bounds.Y, arm, thickness), color);
        Fill(context, new Rectangle(bounds.Right - thickness, bounds.Y, thickness, arm), color);
        Fill(context, new Rectangle(bounds.X, bounds.Bottom - thickness, arm, thickness), color);
        Fill(context, new Rectangle(bounds.X, bounds.Bottom - arm, thickness, arm), color);
        Fill(context, new Rectangle(bounds.Right - arm, bounds.Bottom - thickness, arm, thickness), color);
        Fill(context, new Rectangle(bounds.Right - thickness, bounds.Bottom - arm, thickness, arm), color);
    }

    public static void Scanlines(UiContext context, Rectangle bounds, int step = 3) {
        for (var y = bounds.Y; y < bounds.Bottom; y += step) {
            Fill(context, new Rectangle(bounds.X, y, bounds.Width, 1), UiTheme.Scanline);
        }
    }

    public static void GlowBorder(UiContext context, Rectangle bounds, Color color, int thickness = 3) {
        Border(context, bounds, new Color(color.R, color.G, color.B, (byte)90), thickness + 4);
        Border(context, bounds, color, thickness);
    }

    public static void OrangeEdge(UiContext context, Rectangle bounds) {
        Border(context, bounds, UiTheme.Orange);
    }

    public static void BreathingGlow(UiContext context, Rectangle bounds, Color color, float time) {
        var pulse = 0.35f + 0.45f * (0.5f + 0.5f * MathF.Sin(time * 3f));
        var glow = new Color(color.R, color.G, color.B, (byte)(pulse * 180));
        GlowBorder(context, bounds, glow, 3);
    }

    public static void Text(UiContext context, string text, Vector2 position, Color color, float scale = 1f) {
        if (context.Typeface is not null) {
            context.Typeface.Draw(context.SpriteBatch, text, position, color, scale);
            return;
        }

        SpriteFontText.Draw(
            context.SpriteBatch,
            context.Font,
            text,
            position,
            color,
            scale,
            UiTypeface.TrackingPixels(scale));
    }

    public static string FitDots(UiContext context, string text, float maxWidth, float scale = 1f) {
        return UiTextFit.Clip(text, maxWidth, sample => Measure(context, sample, scale).X);
    }

    public static Vector2 Measure(UiContext context, string text, float scale = 1f) {
        if (context.Typeface is not null) {
            return context.Typeface.Measure(text, scale);
        }

        return SpriteFontText.Measure(context.Font, text, scale, UiTypeface.TrackingPixels(scale));
    }

    /// <summary>Stacked-row advance. Pass <paramref name="text"/> so Chinese/Russian use their own leading.</summary>
    public static float LineBox(UiContext context, float scale = 1f, string? text = null) {
        if (context.Typeface is not null) {
            return string.IsNullOrEmpty(text) ? UiTypeface.LineBox(scale) : UiTypeface.LineBox(scale, text);
        }

        return context.Font.LineSpacing * scale;
    }

    /// <summary>
    ///     Centers glyph ink in <paramref name="bounds"/>. Layout owns the rectangle;
    ///     this is the shared paint path so labels sit on the midline instead of the
    ///     typeface line box (Figma leading sits high, especially on ALL-CAPS Orbitron).
    /// </summary>
    public static void TextCentered(UiContext context, string text, Rectangle bounds, Color color, float scale = 1f) {
        var size = Measure(context, text, scale);
        float inkTop = 0f, inkBottom = size.Y;
        context.Typeface?.ControlInkVertical(scale, text, out inkTop, out inkBottom);
        var x = bounds.X + (bounds.Width - size.X) * 0.5f;
        var y = AlignInk(bounds.Y, bounds.Height, inkTop, inkBottom);
        Text(context, text, new Vector2(MathF.Round(x), MathF.Round(y)), color, scale);
    }

    /// <summary>Same as <see cref="TextCentered"/> — ink in the rect, not the line box.</summary>
    public static void TextCenteredInk(UiContext context, string text, Rectangle bounds, Color color, float scale = 1f) {
        TextCentered(context, text, bounds, color, scale);
    }

    public static void TextRight(UiContext context, string text, Vector2 right, Color color, float scale = 1f) {
        var size = Measure(context, text, scale);
        Text(context, text, new Vector2(right.X - size.X, right.Y), color, scale);
    }

    public static void Padlock(UiContext context, Rectangle bounds, Color color) {
        var body = new Rectangle(bounds.X + bounds.Width / 4, bounds.Y + bounds.Height / 2, bounds.Width / 2, bounds.Height / 2);
        Fill(context, body, color);
        Border(context, new Rectangle(bounds.X + bounds.Width / 3, bounds.Y + 4, bounds.Width / 3, bounds.Height / 2), color, 2);
    }

    public static void Globe(UiContext context, Rectangle bounds, Color color) {
        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        var r = Math.Min(bounds.Width, bounds.Height) / 2 - 2;
        Circle(context, cx, cy, r, color);
        Fill(context, new Rectangle(cx - r, cy, r * 2, 1), color);
        Fill(context, new Rectangle(cx, cy - r, 1, r * 2), color);
        Ellipse(context, cx, cy, r / 2, r, color);
        Ellipse(context, cx, cy, r, r / 3, color);
    }

    public static void People(UiContext context, Rectangle bounds, Color color) {
        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        Circle(context, cx - 6, cy - 5, 4, color);
        Fill(context, new Rectangle(cx - 13, cy + 1, 12, 9), color);
        Circle(context, cx + 5, cy - 6, 5, color);
        Fill(context, new Rectangle(cx - 2, cy + 1, 14, 10), color);
    }

    public static void Star(UiContext context, Rectangle bounds, Color color) {
        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        var r = Math.Max(3, Math.Min(bounds.Width, bounds.Height) / 2 - 1);
        Fill(context, new Rectangle(cx - 1, cy - r, 3, r * 2 + 1), color);
        Fill(context, new Rectangle(cx - r, cy - 1, r * 2 + 1, 3), color);
        Fill(context, new Rectangle(cx - r / 2, cy - r / 2, r + 1, r + 1), color);
    }

    public static void CountBadge(UiContext context, Rectangle button, int count) {
        if (count <= 0) {
            return;
        }

        var label = count > 9 ? "9+" : count.ToString();
        var badge = new Rectangle(button.Right - 16, button.Y - 2, 18, 16);
        SoftDisc(context, new Vector2(badge.X + badge.Width * 0.5f, badge.Y + badge.Height * 0.5f), 8.5f, UiTheme.Red);
        TextCentered(context, label, badge, Color.White, UiType.Caption);
    }

    public static void Gear(UiContext context, Rectangle bounds, Color color) {
        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        var r = Math.Min(bounds.Width, bounds.Height) / 2 - 4;
        Circle(context, cx, cy, r, color);
        Circle(context, cx, cy, r / 2, UiTheme.Bg);
        for (var i = 0; i < 8; i++) {
            var a = i * MathF.PI / 4f;
            var x = (int)(cx + MathF.Cos(a) * (r + 3));
            var y = (int)(cy + MathF.Sin(a) * (r + 3));
            Fill(context, new Rectangle(x - 2, y - 2, 5, 5), color);
        }
    }

    public static void Soldier(UiContext context, Rectangle bounds, Color color) {
        var cx = bounds.X + bounds.Width / 2;
        Circle(context, cx, bounds.Y + 12, 7, color);
        Fill(context, new Rectangle(cx - 10, bounds.Y + 22, 20, 18), color);
        Fill(context, new Rectangle(cx - 3, bounds.Y + 40, 6, 10), color);
    }

    public static void Film(UiContext context, Rectangle bounds, Color color) {
        Border(context, bounds, color, 2);
        for (var y = bounds.Y + 4; y < bounds.Bottom - 4; y += 8) {
            Fill(context, new Rectangle(bounds.X + 3, y, 4, 4), color);
            Fill(context, new Rectangle(bounds.Right - 7, y, 4, 4), color);
        }

        Fill(context, new Rectangle(bounds.X + 10, bounds.Y + 6, bounds.Width - 20, bounds.Height - 12), color * 0.35f);
    }

    public static void ChevronWatermark(UiContext context) {
        var color = new Color(20, 36, 58, 70);
        var cx = UiContext.DesignWidth / 2;
        var cy = UiContext.DesignHeight / 2 + 40;
        for (var i = 0; i < 3; i++) {
            var s = 180 + i * 70;
            Fill(context, new Rectangle(cx - s / 2, cy - 20 + i * 24, s, 8), color);
            Fill(context, new Rectangle(cx - s / 2, cy - 20 + i * 24, 8, 80), color);
            Fill(context, new Rectangle(cx + s / 2 - 8, cy - 20 + i * 24, 8, 80), color);
        }
    }

    public static void HawaiiMap(UiContext context, Rectangle bounds, float pulse) {
        Panel(context, bounds, UiTheme.PanelSolid, UiTheme.CyanSoft);
        var map = new Rectangle(bounds.X + 24, bounds.Y + 48, bounds.Width - 48, bounds.Height - 90);
        Fill(context, map, new Color(18, 32, 48));
        for (var x = map.X; x < map.Right; x += 32) {
            Fill(context, new Rectangle(x, map.Y, 1, map.Height), new Color(40, 70, 100, 80));
        }

        for (var y = map.Y; y < map.Bottom; y += 32) {
            Fill(context, new Rectangle(map.X, y, map.Width, 1), new Color(40, 70, 100, 80));
        }

        // Big Island silhouette (approximate, design-space).
        var ox = map.X + map.Width / 2 - 70;
        var oy = map.Y + 40;
        IslandBlob(context, ox, oy, pulse);
        Text(context, "HILO", new Vector2(ox + 150, oy + 80), UiTheme.Cyan, UiType.Caption);
        Text(context, "KONA", new Vector2(ox - 10, oy + 220), UiTheme.Cyan, UiType.Caption);
        Text(context, "LANI", new Vector2(ox + 40, oy + 20), UiTheme.Cyan, UiType.Caption);

        var reticle = new Rectangle(ox + 70, oy + 110, 70, 70);
        CornerBrackets(context, reticle, UiTheme.Red, 14, 1);
        Text(context, "AREA OF OPERATION", new Vector2(bounds.X + 16, bounds.Y + 12), UiTheme.CyanSoft, UiType.Caption);
        Text(context, "NORTH PACIFIC / HAWAII / MAUNA LOA", new Vector2(bounds.X + 16, bounds.Y + 28), UiTheme.TextMuted, UiType.Caption);
    }

    public static void ThermalScan(UiContext context, Rectangle bounds, float t) {
        Panel(context, bounds, UiTheme.PanelSolid, UiTheme.CyanSoft);
        Text(context, "MAUNA LOA THERMAL ACTIVITY SCAN", new Vector2(bounds.X + 12, bounds.Y + 10), UiTheme.CyanSoft, UiType.Caption);
        var mesh = new Rectangle(bounds.X + 16, bounds.Y + 36, bounds.Width - 32, 210);
        Fill(context, mesh, new Color(8, 14, 24));
        for (var row = 0; row < 10; row++) {
            for (var col = 0; col < 14; col++) {
                var nx = col / 14f;
                var ny = row / 10f;
                var heat = MathF.Max(0, 1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(0.55f, 0.4f)) * 1.8f);
                heat += 0.08f * MathF.Sin(t * 1.4f + col * 0.4f + row * 0.3f);
                var c = heat > 0.75f
                    ? UiTheme.Red
                    : heat > 0.5f
                        ? UiTheme.Orange
                        : heat > 0.28f
                            ? UiTheme.Cyan
                            : new Color(20, 40, 70);
                Fill(context, new Rectangle(mesh.X + col * (mesh.Width / 14), mesh.Y + row * (mesh.Height / 10), mesh.Width / 14 - 1, mesh.Height / 10 - 1), c * 0.85f);
            }
        }

        var legendY = mesh.Bottom + 10;
        Text(context, "LOW", new Vector2(bounds.X + 16, legendY), UiTheme.Cyan, UiType.Caption);
        Text(context, "CRIT", new Vector2(bounds.Right - 70, legendY), UiTheme.Red, UiType.Caption);
        Fill(context, new Rectangle(bounds.X + 50, legendY + 6, bounds.Width - 130, 6), UiTheme.Cyan);
        Fill(context, new Rectangle(bounds.X + 50 + (bounds.Width - 130) / 2, legendY + 6, (bounds.Width - 130) / 4, 6), UiTheme.Orange);
        Fill(context, new Rectangle(bounds.Right - 80 - 40, legendY + 6, 40, 6), UiTheme.Red);

        var graph = new Rectangle(bounds.X + 16, legendY + 28, bounds.Width - 32, 70);
        Border(context, graph, UiTheme.CyanSoft);
        var prev = graph.Bottom - 10;
        for (var x = 0; x < graph.Width; x += 4) {
            var y = graph.Bottom - 8 - (int)(28 + 18 * MathF.Sin(x * 0.04f + t * 0.6f) + 8 * MathF.Sin(x * 0.11f));
            Fill(context, new Rectangle(graph.X + x, Math.Min(prev, y), 3, Math.Abs(prev - y) + 2), UiTheme.Orange);
            prev = y;
        }

        Text(context, "ACTIVITY TREND (10 DAYS)", new Vector2(graph.X, graph.Bottom + 4), UiTheme.TextMuted, UiType.Caption);
    }

    public static void AnomalyList(UiContext context, Rectangle bounds) {
        Panel(context, bounds, UiTheme.PanelSolid, UiTheme.CyanSoft);
        Text(context, "ANOMALIES / CRISIS MANAGEMENT", new Vector2(bounds.X + 12, bounds.Y + 10), UiTheme.CyanSoft, UiType.Caption);
        string[] rows = [
            "SEARCH AND RESCUE          [ ACTIVE ]",
            "EVACUATION CORRIDORS       [ STANDBY ]",
            "CIVILIAN CASUALTIES        [ 1284 ]",
            "UNKNOWN CONTACTS           [ 14 ]",
            "ALERT LEVEL ACTIVE         [ CRISIS ]",
            "ARMED FORCES READINESS     [ DEFCON 1 ]"
        ];
        for (var i = 0; i < rows.Length; i++) {
            var color = i >= 4 ? UiTheme.Red : UiTheme.CyanSoft;
            Text(context, rows[i], new Vector2(bounds.X + 16, bounds.Y + 40 + i * UiTypeface.LineBox(UiType.Small)), color, UiType.Small);
        }
    }

    public static void CubeMark(UiContext context, Rectangle bounds, Color color) {
        Border(context, bounds, color, 2);
        Fill(context, new Rectangle(bounds.X + 4, bounds.Y + 4, bounds.Width / 2, bounds.Height / 2), color * 0.5f);
        Border(context, new Rectangle(bounds.X + bounds.Width / 3, bounds.Y - 3, bounds.Width / 2, bounds.Height / 2), color);
    }

    private static void IslandBlob(UiContext context, int ox, int oy, float pulse) {
        var land = new Color(40, 90, 70);
        var heat = Color.Lerp(UiTheme.Orange, UiTheme.Red, 0.5f + 0.5f * MathF.Sin(pulse));
        Fill(context, new Rectangle(ox + 40, oy + 40, 160, 280), land);
        Fill(context, new Rectangle(ox + 20, oy + 120, 60, 140), land);
        Fill(context, new Rectangle(ox + 160, oy + 80, 70, 160), land);
        Fill(context, new Rectangle(ox + 80, oy + 20, 80, 60), land);
        Fill(context, new Rectangle(ox + 90, oy + 100, 50, 50), heat);
        Fill(context, new Rectangle(ox + 100, oy + 148, 18, 90), heat);
    }

    public static void FillDisc(UiContext context, int cx, int cy, int r, Color color) {
        for (var y = -r; y <= r; y++) {
            var w = (int)MathF.Sqrt(Math.Max(0, r * r - y * y));
            Fill(context, new Rectangle(cx - w, cy + y, w * 2 + 1, 1), color);
        }
    }

    private static void Circle(UiContext context, int cx, int cy, int r, Color color) {
        for (var y = -r; y <= r; y++) {
            var w = (int)MathF.Sqrt(Math.Max(0, r * r - y * y));
            Fill(context, new Rectangle(cx - w, cy + y, 1, 1), color);
            Fill(context, new Rectangle(cx + w, cy + y, 1, 1), color);
        }
    }

    private static void Ellipse(UiContext context, int cx, int cy, int rx, int ry, Color color) {
        for (var a = 0; a < 64; a++) {
            var t = a / 64f * MathF.PI * 2f;
            var x = (int)(cx + MathF.Cos(t) * rx);
            var y = (int)(cy + MathF.Sin(t) * ry);
            Fill(context, new Rectangle(x, y, 1, 1), color);
        }
    }
}
