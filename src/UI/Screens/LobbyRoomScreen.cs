using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class LobbyRoomScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _ready = new();
    private readonly UiButton _start = new();
    private readonly UiCycleField _map = new();
    private readonly UiTextField _chat = new();
    private readonly UiTextPick _log = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private readonly MatchSlotTable _slots;
    private readonly string _lobbyId;
    private MenuLobbyDetail? _lobby;
    private IReadOnlyList<MenuChatLine> _messages = [];
    private readonly IReadOnlyList<SkirmishMapInfo> _maps = SkirmishMapCatalog.All();
    private float _poll;
    private bool _wired;
    private bool _launched;

    public LobbyRoomScreen(MenuHost host, string lobbyId) {
        _host = host;
        _lobbyId = lobbyId;
        _slots = new MatchSlotTable(host, () => host.Custom, 48, 248, 284);
    }

    public override void OnEnter() {
        _map.Bounds = new Rectangle(48, 120, 520, 40);
        _ready.Bounds = new Rectangle(48, 980, 240, 48);
        _start.Bounds = new Rectangle(308, 980, 280, 48);
        _start.ActivateOnConfirm = true;
        _back.Bounds = new Rectangle(1600, 980, 240, 48);
        _chat.Bounds = new Rectangle(1280, 900, 580, UiTheme.TextFieldHeight);
        _chat.Placeholder = _host.T("ui.chat.placeholder");
        _chat.MaxLength = 180;
        _map.LabelAbove = true;
        _map.Options = _maps.Select(m => m.DisplayName).ToList();
        if (!_wired) {
            ResetCustomSlots();
            _ready.Clicked += () => _ = ToggleReadyAsync();
            _start.Clicked += () => _ = StartAsync();
            _back.Clicked += Leave;
            _map.Changed += index => { _ = ChangeMapAsync(); };
            _chat.Submitted += text => { _ = SendChatAsync(text); };
            _wired = true;
        }

        _slots.Bind();
        _ = LoadAsync();
    }

    public override void OnExit() {
        _host.ClearFocus();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _ready.Text = _host.T("ui.common.ready");
        _start.Text = _host.T("ui.lobby.start");
        _back.Text = _host.T("ui.lobby.leave");
        _map.Label = _host.T("ui.lobby.map");
        var isHost = _lobby is not null && _lobby.HostUserId == (_host.Studio?.AccountId ?? -1);
        SyncCustomFromLobby();
        var visible = VisibleSlots();
        var report = MatchSlotRules.Evaluate(_host.Custom);
        var canStart = isHost && report.CanStart;
        _map.Disabled = !isHost;
        _start.Disabled = !canStart;
        _start.Hint = canStart ? "" : _host.T(string.IsNullOrEmpty(report.HintKey) ? "ui.skirmish.rule.min_teams" : report.HintKey);
        UiFit.Apply(context, _ready, _start, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var chatShown = _messages.Take(22).ToList();
        _log.BindChat(
            chatShown.Select(line => line.FromName + ": " + line.Text).ToList(),
            new Vector2(1280, 160),
            22,
            UiType.Caption);
        _host.Social.AddChatNicks(context, _log, chatShown);
        if (_lobby is not null) {
            var slots = Math.Min(_lobby.Slots.Count, Math.Max(2, _lobby.MaxPlayers));
            for (var i = 0; i < slots; i++) {
                var slot = _lobby.Slots[i];
                if (slot.Empty || string.IsNullOrWhiteSpace(slot.Nickname)) {
                    continue;
                }

                var row = _slots.Table.Row(i);
                var label = $"{slot.Nickname}  {slot.Faction}  {(slot.Ready ? _host.T("ui.common.ready") : "")}";
                _host.Social.AddNickInText(
                    context,
                    new Vector2(row.X + 12, row.Y + 8),
                    label,
                    slot.Nickname,
                    UiType.Caption,
                    20,
                    slot.AccountId,
                    online: true);
            }
        }

        var targets = new List<IUiFocusTarget> { _map };
        targets.AddRange(_slots.FocusTargets(visible));
        targets.Add(_ready);
        targets.Add(_start);
        targets.Add(_back);
        targets.Add(_chat);
        _host.Social.AppendNicks(targets);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput, context);

        _map.Update(context, input, previousInput);
        _slots.Update(context, input, previousInput, visible);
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
        } else if (input.PrimaryPressed(previousInput) && !_chat.Bounds.Contains(input.DesignPosition) && !_log.Bounds.Contains(input.DesignPosition)) {
            if (ReferenceEquals(_host.FocusedField, _chat)) {
                _host.ClearFocus();
            }
        }

        _poll += 1f / 60f;
        if (_poll > 0.7f) {
            _poll = 0;
            _ = LoadAsync();
        }

        _ready.Update(context, input, previousInput);
        _start.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Panel(context, new Rectangle(32, 100, 1200, 850), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _lobby?.Name ?? _host.T("ui.lobby.title"), new Vector2(580, 124), UiTheme.Text, UiType.Label);
        UiDraw.Text(context, (_lobby?.MapId ?? "") + "  " + (_lobby?.Status ?? ""), new Vector2(580, 156), UiTheme.CyanSoft, UiType.Caption);
        _slots.Draw(context, VisibleSlots());

        UiDraw.Panel(context, new Rectangle(1264, 100, 620, 850), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.lobby.chat"), new Vector2(1280, 112), UiTheme.Orange, UiType.Body);
        _log.DrawLines(context, i => ChatLinePaint.Menu(_log.Doc.Line(i)));

        _map.Draw(context);
        _chat.Draw(context);
        _ready.Draw(context);
        _start.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.lobby.title"), _lobby?.HostNickname ?? "");
    }

    private async Task LoadAsync() {
        if (_host.Studio is null) {
            return;
        }

        _lobby = await _host.Studio.FetchLobbyAsync(_lobbyId);
        if (_lobby is null) {
            _host.TryBack();
            return;
        }

        var idx = _maps.ToList().FindIndex(m => m.Id == _lobby.MapId);
        _map.Index = Math.Max(0, idx);

        _messages = await _host.Studio.FetchLobbyChatAsync(_lobbyId);
        if (!_launched && string.Equals(_lobby.Status, "started", StringComparison.OrdinalIgnoreCase)) {
            _launched = true;
            _host.Custom.Kind = MatchKind.Custom;
            _host.Custom.MapId = _lobby.MapId;
            _host.Launch(_host.Custom);
        }
    }

    private async Task ToggleReadyAsync() {
        if (_host.Studio is null || _lobby is null) {
            return;
        }

        var mine = _lobby.Slots.FirstOrDefault(s => s.AccountId == _host.Studio.AccountId);
        var next = mine is null || !mine.Ready;
        _lobby = await _host.Studio.SetLobbyReadyAsync(_lobbyId, next, mine?.Faction);
    }

    private async Task ChangeMapAsync() {
        if (!_host.RequireStudio() || _maps.Count == 0) {
            return;
        }

        var map = _maps[Math.Clamp(_map.Index, 0, _maps.Count - 1)];
        var next = await _host.Studio!.SetLobbyMapAsync(_lobbyId, map.Id);
        if (next is null) {
            _host.ShowStudioError();
            return;
        }

        _lobby = next;
    }

    private async Task StartAsync() {
        if (!_host.RequireStudio() || _lobby is null) {
            return;
        }

        var report = MatchSlotRules.Evaluate(_host.Custom);
        if (!report.CanStart) {
            _host.ShowError(_host.T("ui.lobby.title"), _host.T(string.IsNullOrEmpty(report.HintKey) ? "ui.skirmish.rule.min_teams" : report.HintKey));
            return;
        }

        _lobby = await _host.Studio!.StartLobbyAsync(_lobbyId, _host.DataHash);
    }

    private async Task SendChatAsync(string text) {
        if (_host.Studio is null || string.IsNullOrWhiteSpace(text)) {
            return;
        }

        await _host.Studio.SendLobbyChatAsync(_lobbyId, text.Trim());
        _chat.Text = "";
        _messages = await _host.Studio.FetchLobbyChatAsync(_lobbyId);
    }

    private void Leave() {
        _ = _host.Studio?.LeaveLobbyAsync(_lobbyId);
        _host.TryBack();
    }

    private void ResetCustomSlots() {
        var setup = _host.Custom;
        setup.Kind = MatchKind.Custom;
        setup.ResizeSlots(MatchSetup.MaxSlots);
        setup.Slots[0].Kind = MatchSlotKind.Human;
        MatchSlotRules.ClearAssignments(setup.Slots[0]);
        for (var i = 1; i < setup.Slots.Count; i++) {
            MatchSlotRules.ClearOpen(setup.Slots[i]);
        }

        MatchSlotRules.Repair(setup);
    }

    private void SyncCustomFromLobby() {
        if (_lobby is null) {
            return;
        }

        var map = SkirmishMapCatalog.Find(_lobby.MapId, _host.Pack);
        if (_host.Custom.MapId != map.Id || _host.Custom.PlayerSlots != map.PlayerSlots) {
            SkirmishMapCatalog.Apply(_host.Custom, map);
            _host.Custom.Kind = MatchKind.Custom;
        }

        var n = VisibleSlots();
        for (var i = 0; i < n; i++) {
            var slot = _host.Custom.Slots[i];
            var remote = i < _lobby.Slots.Count ? _lobby.Slots[i] : null;
            var empty = remote is null || remote.Empty;
            if (!empty) {
                slot.Kind = MatchSlotKind.Human;
                if (!string.IsNullOrWhiteSpace(remote!.Nickname)) {
                    slot.Name = remote.Nickname;
                }
            } else if (i != 0 && slot.Kind != MatchSlotKind.Ai) {
                MatchSlotRules.ClearOpen(slot);
            }
        }

        MatchSlotRules.Repair(_host.Custom);
    }

    private int VisibleSlots() {
        return Math.Min(MatchSetup.MaxSlots, Math.Max(2, _host.Custom.Slots.Count));
    }
}
