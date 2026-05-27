using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class IntelScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private bool _wired;

    public IntelScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _back.Bounds = MenuLayout.CenterColumn(900);
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Set(_host, _back);
        _focus.Update(input, previousInput, context);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.intel.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        var missions = _host.Pack?.Registry.Missions.Values.OrderBy(m => m.Faction).ThenBy(m => m.MissionIndex).ToList() ?? [];
        for (var i = 0; i < missions.Count; i++) {
            var mission = missions[i];
            var unlocked = _host.Flags.UnlockAll || _host.Flags.Won(mission.Faction, mission.MissionIndex);
            var row = new Rectangle(120, 170 + i * 110, 1680, 96);
            UiDraw.Panel(context, row, UiTheme.PanelSolid, unlocked ? UiTheme.Cyan : UiTheme.Border);
            UiDraw.Text(context, _host.T(mission.TitleKey), new Vector2(row.X + 24, row.Y + 16), unlocked ? UiTheme.Orange : UiTheme.TextMuted, UiType.Callout);
            UiDraw.Text(context, unlocked ? _host.T(mission.BriefingKey) : _host.T("ui.intel.locked"), new Vector2(row.X + 24, row.Y + 52), unlocked ? UiTheme.Text : UiTheme.Red, UiType.Caption);
            if (!unlocked) {
                UiDraw.Padlock(context, new Rectangle(row.Right - 56, row.Y + 28, 28, 32), UiTheme.TextMuted);
            }
        }

        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.intel.title"), "");
    }
}
