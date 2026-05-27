using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class QuickMatchScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _cancel = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _queue = new();
    private bool _queued;
    private string _status = "idle";
    private float _poll;
    private bool _wired;

    public QuickMatchScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _queue.Bounds = MenuLayout.CenterColumn(420);
        _cancel.Bounds = MenuLayout.CenterColumn(490);
        _back.Bounds = MenuLayout.CenterColumn(560);
        if (!_wired) {
            _queue.Clicked += () => _ = QueueAsync();
            _cancel.Clicked += () => _ = CancelAsync();
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _queue, _cancel, _back);
        _ = _host.Studio?.RefreshAsync();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _queue.Text = _host.T("ui.quick.queue");
        _cancel.Text = _host.T("ui.quick.cancel");
        _back.Text = _host.T("ui.common.back");
        _queue.Disabled = _queued || _host.Studio is not { IsConnected: true };
        _cancel.Disabled = !_queued;
        UiFit.Apply(context, _queue, _cancel, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        _queue.Update(context, input, previousInput);
        _cancel.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
        if (_queued) {
            _poll += 0.016f;
            if (_poll > 1f) {
                _poll = 0;
                _ = PollAsync();
            }
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.quick.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        var connected = _host.Studio is { IsConnected: true };
        UiDraw.Text(context, connected ? _host.StatusLine : _host.T("ui.mp.backend_down"), new Vector2(48, 150), connected ? UiTheme.Green : UiTheme.Red, UiType.Small);
        var message = _status switch {
            "searching" => _host.T("ui.quick.searching"),
            "found" => _host.T("ui.quick.found"),
            "fail" => _host.T("ui.mp.backend_down"),
            _ => _host.T("ui.quick.idle")
        };
        UiDraw.TextCentered(context, message, new Rectangle(0, 300, UiContext.DesignWidth, 40), UiTheme.Orange, UiType.Label);
        _queue.Draw(context);
        _cancel.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.quick.title"), message);
    }

    private async Task QueueAsync() {
        if (!_host.RequireStudio()) {
            _status = "fail";
            return;
        }

        _queued = true;
        _status = "searching";
        var result = await _host.Studio!.QueueQuickAsync(_host.DataHash);
        Apply(result);
    }

    private async Task PollAsync() {
        if (_host.Studio is null) {
            return;
        }

        var result = await _host.Studio.PollQueueAsync();
        Apply(result);
    }

    private async Task CancelAsync() {
        _queued = false;
        _status = "idle";
        if (_host.Studio is not null) {
            await _host.Studio.CancelQueueAsync();
        }
    }

    private void Apply(MenuQueueState result) {
        if (result.Found) {
            _status = "found";
            _queued = false;
            var setup = MatchSetup.DefaultSkirmish();
            setup.Kind = MatchKind.Quick;
            _host.Launch(setup);
            return;
        }

        if (!string.IsNullOrEmpty(result.Detail) && result.Status is "error" or "fail") {
            _status = "fail";
            _queued = false;
            return;
        }

        _status = string.IsNullOrEmpty(result.Status) ? "searching" : result.Status;
    }
}
