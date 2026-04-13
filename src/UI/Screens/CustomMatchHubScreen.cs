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
    private readonly List<int?> _tabs = [null];
    private readonly Stack<int?> _closedTabs = new();
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _lobbySpots = Enumerable.Range(0, 24).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot[] _commanderSpots = Enumerable.Range(0, 20).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot[] _tabSpots = Enumerable.Range(0, 8).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot[] _menuSpots = [new(), new(), new(), new()];
    private int _tab;
    private int _selectedLobby;
    private int _selectedCommander = -1;
    private int _menuCommander = -1;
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
        _chat.Bounds = new Rectangle(1280, 900, 580, 40);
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

            for (var i = 0; i < _tabSpots.Length; i++) {
                var tab = i;
                _tabSpots[i].Clicked += () => {
                    if (tab >= _tabs.Count) {
                        return;
                    }

                    _tab = tab;
                    _ = LoadChatAsync();
                };
            }

            _menuSpots[0].Clicked += () => {
                if (_menuCommander < 0 || _menuCommander >= _commanders.Count) {
                    return;
                }

                OpenChat(_commanders[_menuCommander].AccountId);
                _menuCommander = -1;
            };
            _menuSpots[1].Clicked += () => {
                if (_menuCommander < 0 || _menuCommander >= _commanders.Count) {
                    return;
                }

                var target = _commanders[_menuCommander];
                _ = _host.Studio?.SetFriendAsync(target.AccountId, !target.Friend);
                _menuCommander = -1;
                _ = LoadAsync();
            };
            _menuSpots[2].Clicked += () => {
                if (_menuCommander < 0 || _menuCommander >= _commanders.Count) {
                    return;
                }

                var target = _commanders[_menuCommander];
                _ = _host.Studio?.SetFavoriteAsync(target.AccountId, !target.Favorite);
                _menuCommander = -1;
                _ = LoadAsync();
            };
            _menuSpots[3].Clicked += () => {
                if (_menuCommander < 0 || _menuCommander >= _commanders.Count) {
                    return;
                }

                var target = _commanders[_menuCommander];
                _ = _host.Studio?.SetBlockAsync(target.AccountId, !target.Blocked);
                _menuCommander = -1;
                _ = LoadAsync();
            };

            _wired = true;
        }

        if (!_host.Prefs.SeenMultiplayerIntro) {
            _host.Prefs.SeenMultiplayerIntro = true;
            _host.SavePrefs();
            _ = _host.Studio?.MarkMpIntroSeenAsync();
        }

        _ = LoadAsync();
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
        var cycled = HandleChatTabChords(input, previousInput);
        if (!cycled && _menuCommander >= 0 && _menuCommander < _commanders.Count) {
            for (var i = 0; i < _menuSpots.Length; i++) {
                _menuSpots[i].Bounds = MenuItem(i);
                _menuSpots[i].Visible = true;
            }

            _focus.Set(_menuSpots);
            _focus.Update(input, previousInput);
            if (_menuCommander >= 0 && input.PrimaryPressed(previousInput) && !MenuPanel().Contains(input.DesignPosition)) {
                _menuCommander = -1;
            }

            _poll += 1f / 60f;
            if (_poll > 0.75f) {
                _poll = 0;
                _ = LoadAsync();
            }

            return;
        }

        var targets = new List<IUiFocusTarget> { _filter, _create, _refresh, _join, _spectate, _quick, _ranked, _back, _chat };
        for (var i = 0; i < _commanderSpots.Length; i++) {
            _commanderSpots[i].Bounds = CommanderRow(i);
            _commanderSpots[i].WheelScope = _commanderSpots;
            _commanderSpots[i].Visible = i < _commanders.Count;
            if (_commanderSpots[i].Visible) {
                targets.Add(_commanderSpots[i]);
            }
        }

        for (var i = 0; i < _lobbySpots.Length; i++) {
            _lobbySpots[i].Bounds = LobbyRow(i);
            _lobbySpots[i].WheelScope = _lobbySpots;
            _lobbySpots[i].Visible = i < _lobbies.Count;
            if (_lobbySpots[i].Visible) {
                targets.Add(_lobbySpots[i]);
            }
        }

        for (var i = 0; i < _tabSpots.Length; i++) {
            _tabSpots[i].Bounds = ChatTab(i);
            _tabSpots[i].Visible = i < _tabs.Count;
            if (_tabSpots[i].Visible) {
                targets.Add(_tabSpots[i]);
            }
        }

        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput);
        if (cycled) {
            _host.ClearFocus();
            _focus.Focus(_tabSpots[Math.Clamp(_tab, 0, _tabs.Count - 1)]);
        }
        _filter.Update(context, input, previousInput);
        _log.BindChat(
            _chatLines.Take(18).Select(line => line.FromName + ": " + line.Text).ToList(),
            new Vector2(1280, 180),
            18,
            UiType.Caption);
        _log.Update(context, input, previousInput);
        _chat.DeferClipboardChords = _log.Hovered || _log.HasSelection || _log.Doc.Armed;
        _chat.Update(context, input, previousInput);
        if (_chat.Hovered && input.PrimaryPressed(previousInput)) {
            _log.Doc.ClearSelection();
        }
        if (ReferenceEquals(_focus.Current, _chat)) {
            _host.Focus(_chat);
        } else if (ReferenceEquals(_host.FocusedField, _chat)) {
            _host.ClearFocus();
        }

        if (_filterIndex != _filter.Index) {
            _filterIndex = _filter.Index;
            _ = LoadAsync();
        }

        for (var i = 0; i < _commanders.Count; i++) {
            if (CommanderRow(i).Contains(input.DesignPosition) && input.SecondaryPressed(previousInput)) {
                _menuCommander = i;
            }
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

        for (var i = 0; i < _tabs.Count; i++) {
            var tab = ChatTab(i);
            var close = new Rectangle(tab.Right - 18, tab.Y + 6, 14, 14);
            if (i > 0 && close.Contains(input.DesignPosition) && input.PrimaryPressed(previousInput)) {
                CloseTabAt(i);
                break;
            }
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
            var color = _commanderSpots[i].Focused ? UiTheme.CyanSoft : (_commanders[i].Online ? UiTheme.Text : UiTheme.TextMuted);
            var mark = _commanders[i].Online ? "● " : "○ ";
            UiDraw.Text(context, mark + _commanders[i].Name, new Vector2(row.X, row.Y), color, UiType.Caption);
        }

        if (_menuCommander >= 0 && _menuCommander < _commanders.Count) {
            var target = _commanders[_menuCommander];
            var labels = new[] {
                _host.T("ui.mp.chat"),
                target.Friend ? _host.T("ui.mp.unfriend") : _host.T("ui.mp.friend"),
                target.Favorite ? _host.T("ui.mp.unfavorite") : _host.T("ui.mp.favorite"),
                target.Blocked ? _host.T("ui.mp.unblock") : _host.T("ui.mp.block")
            };
            UiDraw.Panel(context, MenuPanel(), UiTheme.PanelSolid, UiTheme.Orange);
            for (var i = 0; i < labels.Length; i++) {
                var row = MenuItem(i);
                var on = _menuSpots[i].Focused;
                if (on) {
                    UiDraw.OrangeEdge(context, row);
                }

                var color = i == 3 && !target.Blocked ? UiTheme.Red : on ? UiTheme.CyanSoft : UiTheme.Text;
                UiDraw.Text(context, labels[i], new Vector2(row.X + 14, row.Y + 6), color, UiType.Caption);
            }
        }

        UiDraw.Panel(context, new Rectangle(488, 170, 760, 780), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.custom.columns"), new Vector2(504, 184), UiTheme.Orange, UiType.Caption);
        if (_lobbies.Count == 0) {
            UiDraw.Text(context, _host.T("ui.custom.empty"), new Vector2(504, 220), UiTheme.TextMuted, UiType.Small);
        }

        for (var i = 0; i < _lobbies.Count; i++) {
            var lobby = _lobbies[i];
            var color = _lobbySpots[i].Focused ? UiTheme.CyanSoft : UiTheme.Text;
            UiDraw.Text(context, $"{lobby.Name}  {lobby.MapId}  {lobby.Players}/{lobby.MaxPlayers}  {lobby.Host}", new Vector2(504, 220 + i * 28), color, UiType.Caption);
        }

        UiDraw.Panel(context, new Rectangle(1264, 100, 620, 850), UiTheme.PanelSolid, UiTheme.Border);
        for (var i = 0; i < _tabs.Count; i++) {
            var tab = ChatTab(i);
            UiDraw.Fill(context, tab, i == _tab ? UiTheme.BgRaised : UiTheme.PanelSolid);
            if (i == _tab || _tabSpots[i].Focused) {
                UiDraw.OrangeEdge(context, tab);
            } else {
                UiDraw.Border(context, tab, UiTheme.Border);
            }

            var label = _tabs[i] is null ? _host.T("ui.mp.chat_all") : PeerName(_tabs[i]!.Value);
            UiDraw.Text(context, label, new Vector2(tab.X + 8, tab.Y + 8), UiTheme.Text, UiType.Caption);
        }

        _log.DrawLines(context, UiTheme.CyanSoft);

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
        _lobbies = await _host.Studio.FetchLobbiesAsync();
        await LoadChatAsync();
    }

    private async Task LoadChatAsync() {
        if (_host.Studio is null) {
            return;
        }

        var peer = _tabs[Math.Clamp(_tab, 0, _tabs.Count - 1)];
        _chatLines = await _host.Studio.FetchChatAsync(peer);
    }

    private async Task SendChatAsync(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            return;
        }

        if (!_host.RequireStudio()) {
            return;
        }

        var peer = _tabs[Math.Clamp(_tab, 0, _tabs.Count - 1)];
        await _host.Studio!.SendChatAsync(peer, text.Trim());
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

    private bool HandleChatTabChords(UiInputSnapshot input, UiInputSnapshot previous) {
        if (input.CloseTabPressed(previous)) {
            _menuCommander = -1;
            CloseCurrentTab();
            return true;
        }

        if (input.ReopenTabPressed(previous)) {
            _menuCommander = -1;
            ReopenClosedTab();
            return true;
        }

        if (!UiPageTabs.TryCycle(ref _tab, _tabs.Count, input, previous)) {
            return false;
        }

        _menuCommander = -1;
        _ = LoadChatAsync();
        return true;
    }

    private void OpenChat(int accountId) {
        if (!_tabs.Contains(accountId)) {
            _tabs.Add(accountId);
        }

        _tab = _tabs.IndexOf(accountId);
        _ = LoadChatAsync();
    }

    private void CloseCurrentTab() {
        CloseTabAt(_tab);
    }

    private void CloseTabAt(int index) {
        if (index <= 0 || index >= _tabs.Count) {
            return;
        }

        _closedTabs.Push(_tabs[index]);
        _tabs.RemoveAt(index);
        _tab = Math.Clamp(_tab > index ? _tab - 1 : _tab, 0, _tabs.Count - 1);
        _ = LoadChatAsync();
    }

    private void ReopenClosedTab() {
        if (_closedTabs.Count == 0) {
            return;
        }

        var id = _closedTabs.Pop();
        if (id is null || _tabs.Contains(id)) {
            return;
        }

        _tabs.Add(id);
        _tab = _tabs.Count - 1;
        _ = LoadChatAsync();
    }

    private string PeerName(int id) {
        return _commanders.FirstOrDefault(c => c.AccountId == id)?.Name ?? id.ToString();
    }

    private Rectangle MenuPanel() {
        return new Rectangle(210, 196 + _menuCommander * 32, 170, 112);
    }

    private Rectangle MenuItem(int index) {
        var panel = MenuPanel();
        return new Rectangle(panel.X, panel.Y + index * 28, panel.Width, 26);
    }

    private static Rectangle CommanderRow(int index) {
        return new Rectangle(48, 170 + index * 32, 400, 28);
    }

    private static Rectangle LobbyRow(int index) {
        return new Rectangle(500, 216 + index * 28, 720, 26);
    }

    private static Rectangle ChatTab(int index) {
        return new Rectangle(1276 + index * 120, 112, 112, 32);
    }
}
