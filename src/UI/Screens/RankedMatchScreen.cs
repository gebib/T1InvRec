using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class RankedMatchScreen : UiScreen {
    private readonly UiButton _ai = new();
    private readonly UiButton _back = new();
    private readonly UiButton _online = new();
    private readonly UiButton _cancel = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private bool _wired;
    private bool _searching;
    private bool _found;
    private int _dots;
    private float _dotTimer;

    public RankedMatchScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _online.Bounds = new Rectangle(620, 780, 320, 52);
        _ai.Bounds = new Rectangle(960, 780, 420, 52);
        _back.Bounds = new Rectangle(1400, 780, 240, 52);
        _cancel.Bounds = new Rectangle(620, 850, 320, 48);
        if (!_wired) {
            _online.Clicked += () => _ = QueueOnlineAsync();
            _ai.Clicked += LaunchAi;
            _cancel.Clicked += () => {
                _searching = false;
                _ = _host.Studio?.CancelQueueAsync();
            };
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _online.Text = _host.T("ui.ranked.match_online");
        _ai.Text = _host.T("ui.ranked.match_ai");
        _back.Text = _host.T("ui.common.back");
        _cancel.Text = _host.T("ui.quick.cancel");
        _online.Disabled = _searching;
        _cancel.Disabled = !_searching;
        UiFit.Apply(context, _online, _ai, _back, _cancel);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Set(_host, _online, _ai, _cancel, _back);
        _focus.Update(input, previousInput, context);
        if (_searching) {
            _dotTimer += 1f / 60f;
            if (_dotTimer > 0.4f) {
                _dotTimer = 0;
                _dots = _dots % 3 + 1;
            }
        }

        _online.Update(context, input, previousInput);
        _ai.Update(context, input, previousInput);
        _cancel.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.ranked.rule"), new Vector2(64, 110), UiTheme.TextMuted, UiType.Small);
        for (var i = 0; i <= 11; i++) {
            var x = 80 + i * 150;
            var dest = new Rectangle(x, 280, 120, 120);
            var tex = context.MenuContent?.Rank(i, i == 11 ? _host.Prefs.RankVariant : "a");
            if (tex is not null) {
                context.SpriteBatch.Draw(tex, dest, Color.White);
            } else {
                UiDraw.Panel(context, dest, UiTheme.PanelSolid, UiTheme.Border);
            }

            if (i == _host.Prefs.RankLevel) {
                UiDraw.OrangeEdge(context, dest);
            }

            UiDraw.TextCentered(context, RankCatalog.DisplayName(i), new Rectangle(x, 410, 120, 28), UiTheme.TextMuted, UiType.Caption);
        }

        _online.Draw(context);
        _ai.Draw(context);
        _cancel.Draw(context);
        _back.Draw(context);
        if (_searching || _found) {
            var dots = new string('.', Math.Clamp(_dots, 1, 3));
            var text = _found ? _host.T("ui.quick.found") : _host.T("ui.quick.searching") + dots;
            UiDraw.TextCentered(context, text, new Rectangle(0, 700, UiContext.DesignWidth, 40), _found ? UiTheme.Green : UiTheme.Orange, UiType.Callout);
        }

        MenuChrome.Draw(context, _host, _host.T("ui.ranked.title"), "");
    }

    private async Task QueueOnlineAsync() {
        if (!_host.RequireStudio()) {
            return;
        }

        _searching = true;
        _found = false;
        var result = await _host.Studio!.QueueRankedAsync(_host.DataHash);
        while (_searching && !result.Found) {
            await Task.Delay(400);
            if (!_searching) {
                return;
            }

            result = await _host.Studio.PollQueueAsync();
        }

        if (!_searching) {
            return;
        }

        if (result.Found) {
            _found = true;
            _searching = false;
            var setup = MatchSetup.DefaultSkirmish();
            setup.Kind = MatchKind.Quick;
            setup.MapId = string.IsNullOrWhiteSpace(result.MapId) ? setup.MapId : result.MapId;
            _host.Launch(setup);
        }
    }

    private void LaunchAi() {
        var setup = MatchSetup.DefaultSkirmish();
        setup.Kind = MatchKind.Skirmish;
        setup.Slots[1].Difficulty = AiDifficulty.ExtinctionEvent;
        _host.Launch(setup);
    }
}
