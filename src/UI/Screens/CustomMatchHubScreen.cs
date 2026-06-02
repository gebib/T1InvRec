using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class CustomMatchHubScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _create = new();
    private readonly UiButton _join = new();
    private readonly UiButton _quick = new();
    private readonly UiButton _ranked = new();
    private readonly UiButton _refresh = new();
    private readonly UiButton _spectate = new();
    private readonly UiCycleField _filter = new();
    private readonly UiTextField _chat = new();
    private readonly UiTextPick _log = new();
    private readonly MenuHost _host;
    private IReadOnlyList<MenuLobbyRow> _lobbies = [];
    private IReadOnlyList<MenuCommanderRow> _commanders = [];
    private IReadOnlyList<MenuChatLine> _chatLines = [];
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _lobbySpots = Enumerable.Range(0, 24).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot[] _commanderSpots = Enumerable.Range(0, 20).Select(_ => new UiHotspot()).ToArray();
    private int _selectedLobby;
    private int _selectedCommander = -1;
    private bool _wired;
    private float _poll;
    private int _filterIndex = -1;

    public CustomMatchHubScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _filter.Bounds = new Rectangle(48, 120, 420, 36);
        _filter.Options = [
            _host.T("ui.mp.filter.all"),
            _host.T("ui.mp.filter.clan"),
            _host.T("ui.mp.filter.friends"),
            _host.T("ui.mp.filter.favorites"),
            _host.T("ui.mp.filter.blocked")
        ];
        _create.Bounds = new Rectangle(500, 120, 160, 40);
        _refresh.Bounds = new Rectangle(672, 120, 160, 40);
        _join.Bounds = new Rectangle(844, 120, 160, 40);
        _spectate.Bounds = new Rectangle(1016, 120, 200, 40);
        _spectate.Disabled = true;
        _quick.Bounds = new Rectangle(48, 980, 280, 48);
        _ranked.Bounds = new Rectangle(340, 980, 280, 48);
        _back.Bounds = new Rectangle(1600, 980, 240, 48);
        _chat.Bounds = new Rectangle(1280, 900, 580, UiTheme.TextFieldHeight);
        _chat.Placeholder = _host.T("ui.chat.placeholder");
        _chat.MaxLength = 180;
        if (!_wired) {
            _create.Clicked += () => _ = CreateAsync();
            _refresh.Clicked += () => _ = LoadAsync();
            _join.Clicked += () => _ = JoinSelectedAsync();
            _quick.Clicked += () => _host.OpenQuickMatch();
            _ranked.Clicked += () => _host.OpenRankedMatch();
            _back.Clicked += () => _host.TryBack();
            _chat.Submitted += text => { _ = SendChatAsync(text); };
            _filter.Changed += index => { _ = LoadAsync(); };
            for (var i = 0; i < _lobbySpots.Length; i++) {
                var row = i;
                _lobbySpots[i].Clicked += () => {
                    if (row >= _lobbies.Count) {
                        return;
                    }

                    if (_selectedLobby == row) {
                        _ = JoinSelectedAsync();
                    } else {
                        _selectedLobby = row;
                    }
                };
            }

            for (var i = 0; i < _commanderSpots.Length; i++) {
                var row = i;
                _commanderSpots[i].Clicked += () => {
                    if (row < _commanders.Count) {
                        _selectedCommander = row;
                    }
                };
            }

            _host.Social.Changed += () => _ = LoadAsync();
            _wired = true;
        }

        if (!_host.Prefs.SeenMultiplayerIntro) {
            _host.Prefs.SeenMultiplayerIntro = true;
            _host.SavePrefs();
            _ = _host.Studio?.MarkMpIntroSeenAsync();
        }

        _ = LoadAsync();
    }

    public override bool TryEscape() {
        return _focus.TryLeaveScope();
    }

    public override void OnExit() {
        _host.ClearFocus();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _create.Text = "+";
        _refresh.Text = _host.T("ui.common.refresh");
        _join.Text = _host.T("ui.common.join");
        _spectate.Text = _host.T("ui.mp.spectate");
        _quick.Text = _host.T("ui.mp.quick");
        _ranked.Text = _host.T("ui.ranked.title");
        _back.Text = _host.T("ui.common.back");
        _filter.Label = "";
        UiFit.Apply(context, _create, _refresh, _join, _spectate, _quick, _ranked, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        for (var i = 0; i < _commanders.Count; i++) {
            var row = CommanderRow(i);
            var mark = _commanders[i].Online ? "● " : "○ ";
            _host.Social.AddNickInText(
                context,
                new Vector2(row.X + 8, row.Y + 4),
                mark + _commanders[i].Name,
                _commanders[i].Name,
                UiType.Caption,
                22,
                _commanders[i].AccountId,
                _commanders[i].Online);
        }

        for (var i = 0; i < _lobbies.Count; i++) {
            var lobby = _lobbies[i];
            var row = LobbyRow(i);
            var line = $"{lobby.Name}  {lobby.MapId}  {lobby.Players}/{lobby.MaxPlayers}  {lobby.Host}";
            _host.Social.AddNickInText(context, new Vector2(row.X + 8, row.Y + 4), line, lobby.Host, UiType.Caption, 22);
        }

        if (_selectedLobby >= 0 && _selectedLobby < _lobbies.Count) {
            _host.Social.AddNickInText(
                context,
                new Vector2(1292, 704),
                _lobbies[_selectedLobby].Host,
                _lobbies[_selectedLobby].Host,
                UiType.Caption,
                22);
        }

        var chatShown = _chatLines.Take(18).ToList();
        _log.BindChat(
            chatShown.Select(line => line.FromName + ": " + line.Text).ToList(),
            new Vector2(1280, 180),
            18,
            UiType.Caption);
        _host.Social.AddChatNicks(context, _log, chatShown);

        var targets = new List<IUiFocusTarget> { _filter, _create, _refresh, _join, _spectate, _quick, _ranked, _back, _chat };
        for (var i = 0; i < _commanderSpots.Length; i++) {
            _commanderSpots[i].Bounds = CommanderRow(i);
            _commanderSpots[i].WheelScope = _commanderSpots;
            _commanderSpots[i].GroupBounds = new Rectangle(32, 100, 440, 850);
            _commanderSpots[i].Visible = i < _commanders.Count;
            if (_commanderSpots[i].Visible) {
                targets.Add(_commanderSpots[i]);
            }
        }

        for (var i = 0; i < _lobbySpots.Length; i++) {
            _lobbySpots[i].Bounds = LobbyRow(i);
            _lobbySpots[i].WheelScope = _lobbySpots;
            _lobbySpots[i].GroupBounds = new Rectangle(488, 170, 760, 780);
            _lobbySpots[i].Visible = i < _lobbies.Count;
            if (_lobbySpots[i].Visible) {
                targets.Add(_lobbySpots[i]);
            }
        }

        _host.Social.AppendNicks(targets);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput, context);
        _filter.Update(context, input, previousInput);
        _log.Update(context, input, previousInput);
        _host.Social.UpdateNicks(context, input, previousInput);
        _chat.DeferClipboardChords = _log.Hovered || _log.HasSelection || _log.Doc.Armed;
        _chat.Update(context, input, previousInput);
        if (_chat.Hovered && input.PrimaryPressed(previousInput)) {
            _log.Doc.ClearSelection();
        }
        if (_chat.Editing) {
            _host.Focus(_chat);
        } else if (ReferenceEquals(_host.FocusedField, _chat)) {
            _host.ClearFocus();
        }

        if (_filterIndex != _filter.Index) {
            _filterIndex = _filter.Index;
            _ = LoadAsync();
        }

        for (var i = 0; i < _lobbies.Count; i++) {
            if (input.DoubleClick && LobbyRow(i).Contains(input.DesignPosition)) {
                _selectedLobby = i;
                _ = JoinSelectedAsync();
                break;
            }
        }

        if (input.RefreshPressed(previousInput)) {
            _ = LoadAsync();
        } else if (input.NewPressed(previousInput)) {
            _ = CreateAsync();
        }

        _poll += 1f / 60f;
        if (_poll > 0.75f) {
            _poll = 0;
            _ = LoadAsync();
        }

        _create.Update(context, input, previousInput);
        _refresh.Update(context, input, previousInput);
        _join.Update(context, input, previousInput);
        _spectate.Update(context, input, previousInput);
        _quick.Update(context, input, previousInput);
        _ranked.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Panel(context, new Rectangle(32, 100, 440, 850), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.mp.commanders"), new Vector2(48, 110), UiTheme.Orange, UiType.Body);
        _filter.Draw(context);
        for (var i = 0; i < _commanders.Count; i++) {
            var row = CommanderRow(i);
            var focused = _commanderSpots[i].Focused;
            var hovered = context.PointerLive && row.Contains(context.Pointer);
            UiDraw.TableRow(context, row, focused, hovered && !focused);
            var color = _commanders[i].Online ? UiTheme.Text : UiTheme.TextMuted;
            var mark = _commanders[i].Online ? "● " : "○ ";
            UiDraw.Text(context, mark + _commanders[i].Name, new Vector2(row.X + 8, row.Y + 4), color, UiType.Caption);
        }

        UiDraw.Panel(context, new Rectangle(488, 170, 760, 780), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.custom.columns"), new Vector2(504, 184), UiTheme.TextAmber, UiType.Caption);
        if (_lobbies.Count == 0) {
            UiDraw.Text(context, _host.T("ui.custom.empty"), new Vector2(504, 220), UiTheme.TextMuted, UiType.Small);
        }

        for (var i = 0; i < _lobbies.Count; i++) {
            var row = LobbyRow(i);
            var lobby = _lobbies[i];
            var focused = _lobbySpots[i].Focused;
            var hovered = context.PointerLive && row.Contains(context.Pointer);
            UiDraw.TableRow(context, row, focused, hovered && !focused);
            UiDraw.Text(context, $"{lobby.Name}  {lobby.MapId}  {lobby.Players}/{lobby.MaxPlayers}  {lobby.Host}", new Vector2(row.X + 8, row.Y + 4), focused ? UiTheme.Text : UiTheme.TextMuted, UiType.Caption);
        }

        UiDraw.Panel(context, new Rectangle(1264, 100, 620, 850), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.mp.chat_all"), new Vector2(1280, 112), UiTheme.Orange, UiType.Body);
        _log.DrawLines(context, i => ChatLinePaint.Menu(_log.Doc.Line(i)));

        var mini = new Rectangle(1280, 620, 580, 260);
        UiDraw.Fill(context, mini, UiTheme.BgRaised);
        UiDraw.Border(context, mini, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.skirmish.map_details"), new Vector2(mini.X + 12, mini.Y + 12), UiTheme.TextMuted, UiType.Caption);
        if (_selectedLobby >= 0 && _selectedLobby < _lobbies.Count) {
            var lobby = _lobbies[_selectedLobby];
            UiDraw.Text(context, lobby.MapId, new Vector2(mini.X + 12, mini.Y + 48), UiTheme.Text, UiType.Body);
            UiDraw.Text(context, lobby.Host, new Vector2(mini.X + 12, mini.Y + 84), UiTheme.CyanSoft, UiType.Caption);
        }

        _chat.Draw(context);
        _create.Draw(context);
        _refresh.Draw(context);
        _join.Draw(context);
        _spectate.Draw(context);
        _quick.Draw(context);
        _ranked.Draw(context);
        _focus.DrawComponentChrome(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.custom.title"), "");
    }

    private async Task LoadAsync() {
        if (_host.Studio is null) {
            return;
        }

        await _host.Studio.RefreshAsync();
        var filter = _filter.Index switch {
            1 => "clan",
            2 => "friends",
            3 => "favorites",
            4 => "blocked",
            _ => "all"
        };
        _commanders = await _host.Studio.FetchCommandersAsync(filter);
        _host.Social.Session.Apply(_commanders, _host.Studio.AccountId);
        _lobbies = await _host.Studio.FetchLobbiesAsync();
        await LoadChatAsync();
    }

    private async Task LoadChatAsync() {
        if (_host.Studio is null) {
            return;
        }

        _chatLines = await _host.Studio.FetchChatAsync(null);
    }

    private async Task SendChatAsync(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            return;
        }

        if (!_host.RequireStudio()) {
            return;
        }

        await _host.Studio!.SendChatAsync(null, text.Trim());
        _chat.Text = "";
        await LoadChatAsync();
    }

    private async Task CreateAsync() {
        if (!_host.RequireStudio()) {
            return;
        }

        var id = await _host.Studio!.CreateLobbyAsync(_host.Custom, _host.DataHash);
        if (string.IsNullOrWhiteSpace(id)) {
            _host.ShowStudioError();
            return;
        }

        _host.OpenLobby(id);
    }

    private async Task JoinSelectedAsync() {
        if (_selectedLobby < 0 || _selectedLobby >= _lobbies.Count) {
            return;
        }

        if (!_host.RequireStudio()) {
            return;
        }

        var id = _lobbies[_selectedLobby].Id;
        if (await _host.Studio!.JoinLobbyAsync(id)) {
            _host.OpenLobby(id);
        } else {
            _host.ShowStudioError();
        }
    }

    private static Rectangle CommanderRow(int index) {
        return new Rectangle(48, 170 + index * 32, 400, 28);
    }

    private static Rectangle LobbyRow(int index) {
        return new Rectangle(500, 216 + index * 28, 720, 26);
    }
}
