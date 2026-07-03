using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class LanScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _browse = new();
    private readonly UiButton _direct = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _hostGame = new();
    private readonly UiButton _ready = new();
    private readonly UiButton _start = new();
    private string _directIp = "192.168.0.10";
    private string _status = "";
    private bool _wired;

    public LanScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _hostGame.Bounds = new Rectangle(80, 180, 360, 52);
        _browse.Bounds = new Rectangle(460, 180, 360, 52);
        _direct.Bounds = new Rectangle(840, 180, 360, 52);
        _ready.Bounds = new Rectangle(80, 820, 280, 52);
        _start.Bounds = new Rectangle(380, 820, 280, 52);
        _back.Bounds = new Rectangle(680, 820, 280, 52);
        if (!_wired) {
            _hostGame.Clicked += Host;
            _browse.Clicked += Browse;
            _direct.Clicked += DirectJoin;
            _ready.Clicked += ToggleReady;
            _start.Clicked += Start;
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _hostGame, _browse, _direct, _ready, _start, _back);
        _status = _host.T("ui.lan.hint");
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _hostGame.Text = _host.T("ui.lan.host");
        _browse.Text = _host.T("ui.lan.browse");
        _direct.Text = _host.T("ui.lan.direct_ip");
        _ready.Text = _host.T("ui.common.ready");
        _start.Text = _host.T("ui.lobby.start");
        _back.Text = _host.T("ui.common.back");
        UiFit.Apply(context, _hostGame, _browse, _direct, _ready, _start, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        foreach (var button in new[] { _hostGame, _browse, _direct, _ready, _start, _back }) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.lan.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        UiDraw.Text(context, _status, new Vector2(48, 140), UiTheme.CyanSoft, UiType.Small);
        UiDraw.Text(context, _host.T("ui.lan.direct_value") + "  " + _directIp, new Vector2(1220, 194), UiTheme.TextMuted, UiType.Small);
        var panel = new Rectangle(80, 260, 1760, 520);
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.skirmish.slots"), new Vector2(panel.X + 16, panel.Y + 16), UiTheme.Orange, UiType.Body);
        for (var i = 0; i < _host.Lan.Slots.Count; i++) {
            var slot = _host.Lan.Slots[i];
            var ready = slot.Ready ? _host.T("ui.common.ready") : "";
            UiDraw.Text(context, $"{i + 1}  {slot.Kind}  {slot.Faction}  team {slot.Team}  {ready}", new Vector2(panel.X + 24, panel.Y + 56 + i * 32), UiTheme.CyanSoft, UiType.Small);
        }

        foreach (var button in new[] { _hostGame, _browse, _direct, _ready, _start, _back }) {
            button.Draw(context);
        }

        MenuChrome.Draw(context, _host, _host.T("ui.lan.title"), _status);
    }

    private void Host() {
        _host.Lan.Kind = MatchKind.Lan;
        _host.Lan.Slots[0].Kind = MatchSlotKind.Human;
        _host.Lan.Slots[0].Name = "Host";
        _host.Lan.Slots[0].Ready = true;
        _status = _host.T("ui.lan.hosting");
    }

    private void Browse() {
        _status = _host.T("ui.lan.none");
    }

    private void DirectJoin() {
        _status = _host.T("ui.lan.direct_try", _directIp);
        _host.Lan.Slots[0].Kind = MatchSlotKind.Human;
        _host.Lan.Slots[1].Kind = MatchSlotKind.Open;
    }

    private void ToggleReady() {
        var slot = _host.Lan.Slots[0];
        slot.Ready = !slot.Ready;
        _status = slot.Ready ? _host.T("ui.common.ready") : _host.T("ui.lan.not_ready");
    }

    private void Start() {
        var report = MatchSlotRules.Evaluate(_host.Lan);
        if (!_host.Lan.Slots[0].Ready) {
            _status = _host.T("ui.lan.need_ready");
            return;
        }

        if (!report.CanStart) {
            _status = string.IsNullOrEmpty(report.HintKey) ? _host.T("ui.skirmish.rule.min_teams") : _host.T(report.HintKey);
            return;
        }

        _host.Lan.Kind = MatchKind.Lan;
        _host.Launch(_host.Lan);
    }
}
