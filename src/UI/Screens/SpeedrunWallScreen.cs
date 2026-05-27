using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class SpeedrunWallScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _tabs = [new(), new(), new()];
    private readonly MenuHost _host;
    private int _filter;
    private bool _wired;

    public SpeedrunWallScreen(MenuHost host) {
        _host = host;
        _filter = _host.SpeedrunWallFaction;
    }

    public override void OnEnter() {
        _back.Bounds = MenuLayout.CenterColumn(960, 280, 52);
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            for (var i = 0; i < 3; i++) {
                var tab = i;
                _tabs[i].Clicked += () => {
                    _filter = tab;
                    _host.SpeedrunWallFaction = tab;
                };
            }

            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var cycled = UiPageTabs.TryCycle(ref _filter, _tabs.Length, input, previousInput);
        if (cycled) {
            _host.SpeedrunWallFaction = _filter;
        }

        var slots = new Rectangle[3];
        var widths = new int[3];
        for (var i = 0; i < 3; i++) {
            var slot = Tab(i);
            var text = _host.T(CampaignLocks.NameKey(CampaignLocks.PlayableEmblems[i]));
            var textW = (int)MathF.Ceiling(UiDraw.Measure(context, text, UiType.Small).X);
            widths[i] = UiFit.ContentWidth(slot.Width, textW, 12);
            slots[i] = slot;
        }

        var packed = UiFit.PackRow(slots, widths);
        for (var i = 0; i < 3; i++) {
            _tabs[i].Bounds = packed[i];
        }

        _focus.Set(_host, _tabs[0], _tabs[1], _tabs[2], _back);
        _focus.Update(input, previousInput, context);
        if (cycled) {
            _focus.Focus(_tabs[_filter]);
        }

        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.speedrun.wall"), new Vector2(48, 100), UiTheme.Orange, UiType.Title);
        for (var i = 0; i < 3; i++) {
            var tab = _tabs[i].Bounds;
            var faction = CampaignLocks.PlayableEmblems[i];
            var hover = context.PointerLive && tab.Contains(context.Pointer);
            UiDraw.Fill(context, tab, UiTheme.BgRaised);
            if (hover || i == _filter || _tabs[i].Focused) {
                UiDraw.OrangeEdge(context, tab);
            } else {
                UiDraw.Border(context, tab, UiEmblem.FactionGlow(faction));
            }

            UiDraw.TextCentered(context, _host.T(CampaignLocks.NameKey(faction)), tab, UiTheme.Text, UiType.Small);
        }

        var board = new Rectangle(120, 200, 1680, 720);
        UiDraw.Panel(context, board, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.speedrun.wall_empty"), new Vector2(board.X + 24, board.Y + 24), UiTheme.TextMuted, UiType.Body);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.speedrun.wall"), "");
    }

    private static Rectangle Tab(int index) {
        return new Rectangle(1400 + index * 150, 100, 140, 40);
    }
}
