using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class SpeedrunFactionScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _go = new();
    private readonly UiButton _wall = new();
    private readonly UiEmblem[] _emblems = [new(), new(), new()];
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private int _selected;
    private bool _wired;

    public SpeedrunFactionScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _go.Bounds = new Rectangle(700, 820, 240, 56);
        _wall.Bounds = new Rectangle(960, 820, 280, 56);
        _back.Bounds = new Rectangle(1260, 820, 240, 56);
        if (!_wired) {
            _go.Clicked += () => _host.LaunchSpeedrun(CampaignLocks.PlayableEmblems[_selected]);
            _wall.Clicked += () => _host.OpenSpeedrunWall();
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _go.Text = _host.T("ui.speedrun.go");
        _wall.Text = _host.T("ui.speedrun.wall");
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _go, _wall, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        for (var i = 0; i < 3; i++) {
            _emblems[i].Bounds = UiEmblem.RowBounds(i, 240, 240, 70);
            _emblems[i].Faction = CampaignLocks.PlayableEmblems[i];
            _emblems[i].Selected = i == _selected;
            _emblems[i].Update(input);
        }

        _focus.Set(_host, _emblems[0], _emblems[1], _emblems[2], _go, _wall, _back);
        _focus.Update(input, previousInput, context);
        for (var i = 0; i < 3; i++) {
            if (_emblems[i].Activated(input, previousInput)) {
                _selected = i;
            }
        }

        _go.Update(context, input, previousInput);
        _wall.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.speedrun.stats"), new Vector2(64, 110), UiTheme.CyanSoft, UiType.Body);
        foreach (var emblem in _emblems) {
            emblem.Draw(context);
        }

        _go.Draw(context);
        _wall.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.menu.speedrun"), "");
    }
}
