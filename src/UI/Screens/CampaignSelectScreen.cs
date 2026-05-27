using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class CampaignSelectScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiEmblem[] _emblems = [new(), new(), new()];
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private bool _wired;

    public CampaignSelectScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _back.Bounds = MenuLayout.CenterColumn(860, 360, 56);
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        for (var i = 0; i < 3; i++) {
            var faction = CampaignLocks.PlayableEmblems[i];
            _emblems[i].Bounds = UiEmblem.RowBounds(i);
            _emblems[i].Faction = faction;
            _emblems[i].Locked = !CampaignLocks.FactionUnlocked(_host.Flags, faction);
            _emblems[i].Complete = CampaignLocks.CampaignComplete(_host.Flags, faction);
            _emblems[i].Selected = false;
            _emblems[i].Update(input);
        }

        _focus.Set(_host, _emblems[0], _emblems[1], _emblems[2], _back);
        _focus.Update(input, previousInput, context);
        for (var i = 0; i < 3; i++) {
            if (!_emblems[i].Activated(input, previousInput)) {
                continue;
            }

            var faction = CampaignLocks.PlayableEmblems[i];
            _host.CampaignFaction = faction;
            if (_emblems[i].Locked) {
                _host.FooterHint = _host.T("ui.campaign.locked_story");
            } else {
                _host.OpenMissions(faction);
            }
        }

        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var title = _host.T("ui.campaign.title");
        foreach (var emblem in _emblems) {
            emblem.Draw(context);
        }

        _back.Draw(context);
        MenuChrome.Draw(context, _host, title, _host.T(CampaignLocks.FullNameKey(_host.CampaignFaction)));
    }
}
