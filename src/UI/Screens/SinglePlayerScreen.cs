using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class SinglePlayerScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _campaign = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _skirmish = new();
    private readonly UiButton _speedrun = new();
    private bool _wired;

    public SinglePlayerScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _campaign.Bounds = MenuLayout.MainButtons(0);
        _skirmish.Bounds = MenuLayout.MainButtons(1);
        _speedrun.Bounds = MenuLayout.MainButtons(2);
        _back.Bounds = MenuLayout.MainButtons(3);
        if (!_wired) {
            _campaign.Clicked += () => _host.OpenCampaign();
            _skirmish.Clicked += () => _host.OpenSkirmish();
            _speedrun.Clicked += () => _host.OpenSpeedrun();
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _campaign, _skirmish, _speedrun, _back);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _campaign.Text = _host.T("ui.menu.campaigns");
        _campaign.Hint = _host.T("ui.menu.hint.campaigns");
        _skirmish.Text = _host.T("ui.menu.skirmish");
        _skirmish.Hint = _host.T("ui.menu.hint.skirmish");
        _speedrun.Text = _host.T("ui.menu.speedrun");
        _speedrun.Locked = !CampaignLocks.SpeedrunUnlocked(_host.Flags);
        _speedrun.Hint = _speedrun.Locked ? _host.T("ui.speedrun.locked") : _host.T("ui.menu.hint.speedrun");
        _back.Text = _host.T("ui.common.back");
        _back.Hint = _host.T("ui.common.back");
        UiFit.Apply(context, _campaign, _skirmish, _speedrun, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        foreach (var button in new[] { _campaign, _skirmish, _speedrun, _back }) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        foreach (var button in new[] { _campaign, _skirmish, _speedrun, _back }) {
            button.Draw(context);
        }

        MenuChrome.Draw(context, _host, _host.T("ui.menu.single_player"), _focus.Hint);
    }
}
