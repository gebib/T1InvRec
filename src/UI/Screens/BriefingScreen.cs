using Microsoft.Xna.Framework;
using T1InvRec.Data.Definitions;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class BriefingScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly MissionDef _mission;
    private readonly UiButton _start = new();
    private bool _wired;

    public BriefingScreen(MenuHost host, MissionDef mission) {
        _host = host;
        _mission = mission;
    }

    public override void OnEnter() {
        _start.Bounds = new Rectangle(620, 860, 320, 56);
        _back.Bounds = new Rectangle(980, 860, 320, 56);
        if (!_wired) {
            _start.Clicked += Start;
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _start, _back);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _start.Text = _host.T("ui.common.start");
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _start, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        _start.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.campaign.briefing"), new Vector2(48, 92), UiTheme.TextMuted, UiType.Body);
        UiDraw.Text(context, _host.T(_mission.TitleKey), new Vector2(48, 124), UiTheme.Orange, UiType.Display);
        var panel = new Rectangle(120, 200, 1680, 620);
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.CyanSoft);
        UiDraw.Text(context, _host.T(_mission.BriefingKey), new Vector2(panel.X + 32, panel.Y + 32), UiTheme.Text, UiType.Body);
        UiDraw.Text(context, _host.T("ui.campaign.objectives"), new Vector2(panel.X + 32, panel.Y + 180), UiTheme.Orange, UiType.Callout);
        float y = panel.Y + 220;
        foreach (var objective in _mission.Objectives) {
            var line = "•  " + _host.T(objective.TextKey);
            UiDraw.Text(context, line, new Vector2(panel.X + 48, y), UiTheme.CyanSoft, UiType.Body);
            y += UiDraw.LineBox(context, UiType.Body, line);
        }

        UiDraw.Text(context, _host.T(_mission.Win.TextKey), new Vector2(panel.X + 48, y + 12), UiTheme.Text, UiType.Body);
        if (_host.SpeedrunSelected) {
            UiDraw.Text(context, _host.T("ui.speedrun.flag"), new Vector2(panel.X + 32, panel.Bottom - 48), UiTheme.Orange, UiType.Body);
        }

        _start.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.campaign.briefing"), _host.T(_mission.TitleKey));
    }

    private void Start() {
        var setup = MatchSetup.Campaign(_mission.Id, _mission.MapId, _mission.Faction, _host.SpeedrunSelected);
        _host.Launch(setup);
    }
}
