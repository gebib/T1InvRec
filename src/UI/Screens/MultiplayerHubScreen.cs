using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class MultiplayerHubScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _coop = new();
    private readonly UiButton _custom = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _lan = new();
    private readonly UiButton _profile = new();
    private readonly UiButton _quick = new();
    private readonly UiButton _replays = new();
    private readonly UiButton _survival = new();
    private bool _wired;

    public MultiplayerHubScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _quick.Bounds = MenuLayout.CenterColumn(220);
        _custom.Bounds = MenuLayout.CenterColumn(286);
        _lan.Bounds = MenuLayout.CenterColumn(352);
        _replays.Bounds = MenuLayout.CenterColumn(418);
        _profile.Bounds = MenuLayout.CenterColumn(484);
        _survival.Bounds = MenuLayout.CenterColumn(550);
        _coop.Bounds = MenuLayout.CenterColumn(616);
        _back.Bounds = MenuLayout.CenterColumn(700);
        _survival.Locked = true;
        _coop.Locked = true;
        if (!_wired) {
            _quick.Clicked += () => _host.OpenQuickMatch();
            _custom.Clicked += () => _host.OpenCustomGames();
            _lan.Clicked += () => _host.OpenLan();
            _replays.Clicked += () => _host.OpenReplays();
            _profile.Clicked += () => _host.OpenProfile();
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _quick, _custom, _lan, _replays, _profile, _survival, _coop, _back);
        _ = _host.Studio?.RefreshAsync();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _quick.Text = _host.T("ui.mp.quick");
        _custom.Text = _host.T("ui.mp.custom");
        _lan.Text = _host.T("ui.mp.lan");
        _replays.Text = _host.T("ui.mp.replays");
        _profile.Text = _host.T("ui.mp.profile");
        _survival.Text = _host.T("ui.mp.survival");
        _survival.Hint = _host.T("ui.mp.locked_reason");
        _coop.Text = _host.T("ui.mp.coop");
        _coop.Hint = _host.T("ui.mp.locked_reason");
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, [.. Buttons()]);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        foreach (var button in Buttons()) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.mp.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        var status = _host.Studio is { IsConnected: true }
            ? _host.StatusLine
            : _host.T("ui.mp.backend_down");
        UiDraw.Text(context, status, new Vector2(48, 140), _host.Studio is { IsConnected: true } ? UiTheme.Green : UiTheme.Red, UiType.Small);
        UiDraw.Text(context, _host.HashLine, new Vector2(48, 168), UiTheme.TextMuted, UiType.Caption);
        foreach (var button in Buttons()) {
            button.Draw(context);
        }

        MenuChrome.Draw(context, _host, _host.T("ui.mp.title"), _focus.Hint);
    }

    private IEnumerable<UiButton> Buttons() {
        yield return _quick;
        yield return _custom;
        yield return _lan;
        yield return _replays;
        yield return _profile;
        yield return _survival;
        yield return _coop;
        yield return _back;
    }
}
