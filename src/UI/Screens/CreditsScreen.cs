using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class CreditsScreen : UiScreen {
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private readonly UiScrollBar _scrollBar = new();
    private float _offset;

    public CreditsScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _offset = 0;
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Set(_host);
        _focus.Update(input, previousInput, context);
        var span = CreditsSpan(context);
        var travel = Math.Max(1, (int)MathF.Ceiling(900f + span));
        var count = travel + 840;
        _scrollBar.Track = new Rectangle(UiContext.DesignWidth - 8 - UiDraw.ScrollWidth, 120, UiDraw.ScrollWidth, 840);
        var barOffset = _scrollBar.Update((int)_offset, 840, count, input, previousInput);
        if (_scrollBar.Busy) {
            _offset = barOffset;
        } else {
            _offset += 42f * (1f / 60f);
            var scrollSteps = UiNav.VerticalSteps(input, previousInput);
            if (scrollSteps != 0) {
                _offset += scrollSteps * 48f;
            }
        }

        if (!_scrollBar.Busy
            && ((input.PrimaryPressed(previousInput) && !MenuChrome.HitsHeaderButton(input.DesignPosition))
                || (input.ActivatePressed(previousInput) && !_host.Globe.Focused && !_host.Friends.Focused))) {
            _host.TryBack();
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var y = 900 - _offset;
        DrawBlock(context, _host.T("ui.credits.studio"), y, UiTheme.Gold, UiType.Display);
        DrawBlock(context, _host.T("ui.credits.body"), y + 80, UiTheme.Text, UiType.Label);
        DrawBlock(context, _host.T("ui.credits.post"), y + 220, UiTheme.CyanSoft, UiType.Callout);
        var skip = _host.T("ui.credits.skip");
        UiDraw.TextCentered(context, skip, new Rectangle(0, 1000, UiContext.DesignWidth, 30), UiTheme.TextMuted, UiType.Caption);
        var track = new Rectangle(UiContext.DesignWidth - 8 - UiDraw.ScrollWidth, 120, UiDraw.ScrollWidth, 840);
        var span = CreditsSpan(context);
        var travel = Math.Max(1, (int)MathF.Ceiling(900f + span));
        _scrollBar.Track = track;
        _scrollBar.Draw(context, (int)_offset, 840, travel + 840);
        MenuChrome.Draw(context, _host, _host.T("ui.credits.title"), skip);
    }

    private float CreditsSpan(UiContext context) {
        var y = 220f;
        foreach (var line in _host.T("ui.credits.post").Replace("\r", "").Split('\n')) {
            y += UiDraw.LineBox(context, UiType.Callout, line);
        }

        return y;
    }

    private static void DrawBlock(UiContext context, string text, float y, Color color, float scale) {
        foreach (var line in text.Replace("\r", "").Split('\n')) {
            var size = UiDraw.Measure(context, line, scale);
            UiDraw.Text(context, line, new Vector2((UiContext.DesignWidth - size.X) * 0.5f, y), color, scale);
            y += UiDraw.LineBox(context, scale, line);
        }
    }
}
