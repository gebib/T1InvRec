using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class FindMatchScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _cancel = new();
    private readonly UiButton _one = new();
    private readonly UiButton _two = new();
    private readonly UiTextField _chat = new();
    private readonly UiTextPick _log = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private readonly bool _lan;
    private bool _searching;
    private bool _found;
    private int _dots;
    private float _dotTimer;
    private float _poll;
    private bool _wired;
    private IReadOnlyList<MenuChatLine> _chatLines = [];

    public FindMatchScreen(MenuHost host, bool lan) {
        _host = host;
        _lan = lan;
    }

    public override void OnEnter() {
        _one.Bounds = new Rectangle(700, 360, 240, 56);
        _two.Bounds = new Rectangle(980, 360, 240, 56);
        _cancel.Bounds = new Rectangle(700, 720, 240, 52);
        _back.Bounds = new Rectangle(980, 720, 240, 52);
        _chat.Bounds = new Rectangle(1264, 900, 620, UiTheme.TextFieldHeight);
        _chat.Placeholder = _host.T("ui.chat.placeholder");
        _chat.MaxLength = 180;
        if (!_wired) {
            _one.Clicked += () => _ = SearchAsync("1v1");
            _two.Clicked += () => _ = SearchAsync("2v2");
            _cancel.Clicked += () => {
                _searching = false;
                _ = _host.Studio?.CancelQueueAsync();
            };
            _back.Clicked += () => _host.TryBack();
            _chat.Submitted += text => { _ = SendChatAsync(text); };
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _one.Text = _host.T("ui.quick.one");
        _two.Text = _host.T("ui.quick.two");
        _cancel.Text = _host.T("ui.quick.cancel");
        _back.Text = _host.T("ui.common.back");
        _cancel.Disabled = !_searching;
        UiFit.Apply(context, _one, _two, _cancel, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var chatShown = _chatLines.Take(22).ToList();
        _log.BindChat(
            chatShown.Select(line => line.FromName + ": " + line.Text).ToList(),
            new Vector2(1280, 160),
            22,
            UiType.Caption);
        _host.Social.AddChatNicks(context, _log, chatShown);
        var targets = new List<IUiFocusTarget> { _one, _two, _cancel, _back, _chat };
        _host.Social.AppendNicks(targets);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput, context);

        if (_searching) {
            _dotTimer += 1f / 60f;
            if (_dotTimer > 0.4f) {
                _dotTimer = 0;
                _dots = _dots % 3 + 1;
            }
        }

        _one.Update(context, input, previousInput);
        _two.Update(context, input, previousInput);
        _cancel.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
        _log.Update(context, input, previousInput);
        _host.Social.UpdateNicks(context, input, previousInput);
        _chat.DeferClipboardChords = _log.Hovered || _log.HasSelection || _log.Doc.Armed;
        _chat.Update(context, input, previousInput);
        if (_chat.Editing) {
            _host.Focus(_chat);
        } else if (ReferenceEquals(_host.FocusedField, _chat)) {
            _host.ClearFocus();
        }

        if (_chat.Hovered && input.PrimaryPressed(previousInput)) {
            _log.Doc.ClearSelection();
        }

        _poll += 1f / 60f;
        if (_poll > 0.75f) {
            _poll = 0;
            _ = LoadChatAsync();
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var title = _lan ? _host.T("ui.mp.lan") : _host.T("ui.quick.title");
        UiDraw.Text(context, title, new Vector2(48, 100), UiTheme.Text, UiType.Title);
        _one.Draw(context);
        _two.Draw(context);
        if (_searching || _found) {
            var cx = 960;
            var cy = 560;
            var angle = -_host.Time * 4f;
            for (var i = 0; i < 12; i++) {
                var a = angle + i * MathF.PI * 2f / 12f;
                var p = new Rectangle(cx + (int)(MathF.Cos(a) * 40) - 4, cy + (int)(MathF.Sin(a) * 40) - 4, 8, 8);
                UiDraw.Fill(context, p, Color.Lerp(UiTheme.Cyan, UiTheme.Orange, i / 12f));
            }

            var dots = new string('.', Math.Clamp(_dots, 1, 3));
            var text = _found ? _host.T("ui.quick.found") : _host.T("ui.quick.searching") + dots;
            UiDraw.TextCentered(context, text, new Rectangle(0, 620, UiContext.DesignWidth, 40), _found ? UiTheme.Green : UiTheme.Orange, UiType.Label);
        }

        _cancel.Draw(context);
        _back.Draw(context);
        UiDraw.Panel(context, new Rectangle(1264, 100, 620, 850), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.mp.chat"), new Vector2(1280, 112), UiTheme.Orange, UiType.Body);
        _log.DrawLines(context, i => ChatLinePaint.Menu(_log.Doc.Line(i)));

        _chat.Draw(context);
        MenuChrome.Draw(context, _host, title, "");
    }

    private async Task LoadChatAsync() {
        if (_host.Studio is null) {
            return;
        }

        _chatLines = await _host.Studio.FetchChannelChatAsync("queue");
    }

    private async Task SendChatAsync(string text) {
        if (_host.Studio is null || string.IsNullOrWhiteSpace(text)) {
            return;
        }

        await _host.Studio.SendChannelChatAsync("queue", text.Trim());
        _chat.Text = "";
        await LoadChatAsync();
    }

    private async Task SearchAsync(string mode) {
        if (!_lan && !_host.RequireStudio()) {
            return;
        }

        _searching = true;
        _found = false;
        var playlist = mode == "2v2" ? "quick-2v2" : "quick-1v1";
        if (_host.Studio is { IsConnected: true } && !_lan) {
            var result = await _host.Studio.QueueQuickAsync(_host.DataHash, playlist);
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
                return;
            }
        }

        if (_lan) {
            await Task.Delay(1200);
            if (!_searching) {
                return;
            }

            _found = true;
            _searching = false;
            var local = MatchSetup.DefaultSkirmish();
            local.Kind = MatchKind.Lan;
            _host.Launch(local);
        }
    }
}
