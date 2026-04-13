using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

/// <summary>
///     Rasterization probe. Open with debug terminal <c>goto crisp</c>. Not in the player menu graph.
/// </summary>
public sealed class UiCrispScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly MenuHost _host;
    private bool _wired;

    public UiCrispScreen(MenuHost host) {
        _host = host;
        _back.UseAtlas = false;
        _back.Style = UiButtonStyle.Footer;
    }

    public override void OnEnter() {
        _back.Bounds = new Rectangle(48, 940, 200, 48);
        _back.Text = _host.T("ui.common.back");
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        UiFit.Apply(context, _back);
        _back.Update(context, input, previousInput);
        if (_back.Focused && input.ActivatePressed(previousInput)) {
            _host.TryBack();
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Panel(context, new Rectangle(32, 88, 1856, 900), UiTheme.PanelSolid, UiTheme.Border);

        var pp = context.GraphicsDevice.PresentationParameters;
        var vp = context.GraphicsDevice.Viewport;
        var msaa = pp.MultiSampleCount;
        string[] diag = [
            $"Backbuffer: {pp.BackBufferWidth}x{pp.BackBufferHeight}",
            $"Viewport:   {vp.Width}x{vp.Height}",
            $"UI logical: {UiContext.DesignWidth}x{UiContext.DesignHeight}",
            $"Scale:      {context.Scale:0.###}  offset {context.DesignOffset.X},{context.DesignOffset.Y}",
            $"Sampler:    LinearClamp (text/AA)  PointClamp (native photos)",
            $"MSAA:       {msaa}"
        ];
        for (var i = 0; i < diag.Length; i++) {
            UiDraw.Text(context, diag[i], new Vector2(56, 108 + i * UiTypeface.LineBox(UiType.Small)), UiTheme.CyanSoft, UiType.Small);
        }

        var sizes = new[] { 14, 16, 18, 20, 24, 28, 32 };
        var textY = 268f;
        UiDraw.Text(context, "ABCDEFGHIJKLMNOPQRSTUVWXYZ", new Vector2(56, textY), UiTheme.Text, UiType.Label);
        textY += UiTypeface.LineBox(1f);
        UiDraw.Text(context, "abcdefghijklmnopqrstuvwxyz", new Vector2(56, textY), UiTheme.Text, UiType.Label);
        textY += UiTypeface.LineBox(UiType.Label);
        UiDraw.Text(context, "0123456789", new Vector2(56, textY), UiTheme.Orange, UiType.Label);
        textY += UiTypeface.LineBox(1f);
        UiDraw.Text(context, "The quick brown fox jumps over the lazy dog.", new Vector2(56, textY), UiTheme.Text, UiType.Body);
        textY += UiTypeface.LineBox(UiType.Body) + 8;
        UiDraw.Text(
            context,
            $"ref {UiType.ReferenceSize}px  track {UiType.TrackingEm:0.###}em  leading {UiType.LineHeightEm:0.##}  min {UiType.MinPixels}px",
            new Vector2(56, textY),
            UiTheme.CyanSoft,
            UiType.Small);
        textY += UiTypeface.LineBox(UiType.Small);
        UiDraw.Text(
            context,
            $"cyr size {UiType.Cyrillic.SizeEm:0.###}  track {UiType.Cyrillic.TrackingEm:0.###}em  lead {UiType.Cyrillic.LineHeightEm:0.##}    cjk size {UiType.Cjk.SizeEm:0.###}  track {UiType.Cjk.TrackingEm:0.###}em  lead {UiType.Cjk.LineHeightEm:0.##}",
            new Vector2(56, textY),
            UiTheme.CyanSoft,
            UiType.Small);
        textY += UiTypeface.LineBox(UiType.Small);
        UiDraw.Text(
            context,
            "こんにちは  한글  مرحبا  ሰላም  单人  Русский",
            new Vector2(56, textY),
            UiTheme.Orange,
            UiType.Body);
        textY += UiTypeface.LineBox(UiType.Small) + 12;
        foreach (var px in sizes) {
            var scale = px / UiType.ReferenceSize;
            UiDraw.Text(context, px + "px  Orbitron Bold  T1InvRec", new Vector2(56, textY), UiTheme.Text, scale);
            textY += UiTypeface.LineBox(scale);
        }

        var lineX = 1100;
        UiDraw.Fill(context, new Rectangle(lineX, 120, 760, 1), UiTheme.Orange);
        UiDraw.Fill(context, new Rectangle(lineX, 120, 1, 200), UiTheme.Orange);
        UiDraw.Fill(context, new Rectangle(lineX, 330, 760, 2), UiTheme.Cyan);
        UiDraw.Panel(context, new Rectangle(lineX, 360, 320, 120), UiTheme.BgRaised, UiTheme.Border);
        UiDraw.OrangeEdge(context, new Rectangle(lineX, 500, 320, 56));
        UiDraw.Text(context, "1px H / 1px V / 2px / panel / orange edge", new Vector2(lineX, 570), UiTheme.TextMuted, UiType.Caption);

        if (context.MenuContent?.TryGet("studioLogo", out var logo) == true) {
            var dest = new Rectangle(lineX, 620, logo.Width, logo.Height);
            if (dest.Bottom > 920 || dest.Right > 1880) {
                UiDraw.Text(context, "logo native " + logo.Width + "x" + logo.Height + " (clipped from probe)", new Vector2(lineX, 620), UiTheme.TextMuted, UiType.Caption);
            } else {
                context.SpriteBatch.Draw(logo, dest, Color.White);
                UiDraw.Text(context, "native logo  " + logo.Width + "x" + logo.Height, new Vector2(lineX, dest.Bottom + 8), UiTheme.TextMuted, UiType.Caption);
            }
        }

        _back.Draw(context);
        MenuChrome.Draw(context, _host, "UI crisp probe", "");
    }
}
