using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class CustomGamesScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _create = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiCycleField _map = new();
    private readonly UiCycleField _privacy = new();
    private readonly UiButton _refresh = new();
    private readonly UiHotspot[] _lobbySpots = Enumerable.Range(0, 16).Select(_ => new UiHotspot()).ToArray();
    private IReadOnlyList<MenuLobbyRow> _lobbies = [];
    private int _selected;
    private bool _wired;

    public CustomGamesScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _refresh.Bounds = new Rectangle(80, 200, 220, 48);
        _create.Bounds = new Rectangle(320, 200, 220, 48);
        _back.Bounds = MenuLayout.CenterColumn(900);
        _map.Bounds = new Rectangle(80, 140, 700, 40);
        _privacy.Bounds = new Rectangle(820, 140, 700, 40);
        _map.Options = _host.PlayableMaps().Select(m => m.ShownName).DefaultIfEmpty("Hilo Bay").ToList();
        _privacy.Options = [
            _host.T("ui.custom.privacy.public"),
            _host.T("ui.custom.privacy.friends"),
            _host.T("ui.custom.privacy.private")
        ];
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _refresh.Clicked += () => _ = LoadAsync();
            _create.Clicked += () => _ = CreateAsync();
            for (var i = 0; i < _lobbySpots.Length; i++) {
                var row = i;
                _lobbySpots[i].Clicked += () => {
                    if (row < _lobbies.Count) {
                        _selected = row;
                    }
                };
            }

            _wired = true;
        }
        _ = LoadAsync();
    }

    public override bool TryEscape() {
        return _focus.TryLeaveScope();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _create.Text = _host.T("ui.common.create");
        _refresh.Text = _host.T("ui.common.refresh");
        _map.Label = _host.T("ui.skirmish.map");
        _privacy.Label = _host.T("ui.custom.privacy");
        UiFit.Apply(context, _create, _refresh, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        for (var i = 0; i < _lobbies.Count; i++) {
            var lobby = _lobbies[i];
            var row = Row(i);
            var line = $"{lobby.Name,-16} {lobby.MapId,-16} {lobby.Players}/{lobby.MaxPlayers}    {lobby.Privacy,-10} {lobby.Host}";
            _host.Social.AddNickInText(context, new Vector2(row.X + 8, row.Y + 8), line, lobby.Host, UiType.Caption, 24);
        }

        var targets = new List<IUiFocusTarget> { _map, _privacy, _create, _refresh, _back };
        for (var i = 0; i < _lobbySpots.Length; i++) {
            _lobbySpots[i].Bounds = Row(i);
            _lobbySpots[i].WheelScope = _lobbySpots;
            _lobbySpots[i].GroupBounds = new Rectangle(80, 280, 1760, 580);
            _lobbySpots[i].Visible = i < _lobbies.Count;
            if (_lobbySpots[i].Visible) {
                targets.Add(_lobbySpots[i]);
            }
        }

        _host.Social.AppendNicks(targets);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput, context);
        _map.Update(context, input, previousInput);
        _privacy.Update(context, input, previousInput);
        _create.Update(context, input, previousInput);
        _refresh.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
        _host.Social.UpdateNicks(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Text(context, _host.T("ui.custom.title"), new Vector2(48, 92), UiTheme.Text, UiType.Title);
        UiDraw.Text(context, _host.HashLine, new Vector2(48, 250), UiTheme.TextMuted, UiType.Caption);
        var connected = _host.Studio is { IsConnected: true };
        UiDraw.Text(context, connected ? _host.StatusLine : _host.T("ui.mp.backend_down"), new Vector2(560, 250), connected ? UiTheme.Green : UiTheme.Red, UiType.Caption);
        _map.Draw(context);
        _privacy.Draw(context);
        _create.Draw(context);
        _refresh.Draw(context);
        var table = new Rectangle(80, 280, 1760, 580);
        UiDraw.Panel(context, table, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.custom.columns"), new Vector2(table.X + 16, table.Y + 12), UiTheme.TextAmber, UiType.Caption);
        if (_lobbies.Count == 0) {
            UiDraw.Text(context, _host.T("ui.custom.empty"), new Vector2(table.X + 16, table.Y + 48), UiTheme.TextMuted, UiType.Body);
        }

        for (var i = 0; i < _lobbies.Count; i++) {
            var row = Row(i);
            var lobby = _lobbies[i];
            var focused = _lobbySpots[i].Focused;
            var hovered = context.PointerLive && row.Contains(context.Pointer);
            UiDraw.TableRow(context, row, focused, hovered && !focused);
            UiDraw.Text(context, $"{lobby.Name,-16} {lobby.MapId,-16} {lobby.Players}/{lobby.MaxPlayers}    {lobby.Privacy,-10} {lobby.Host}", new Vector2(row.X + 8, row.Y + 8), focused ? UiTheme.Text : UiTheme.TextMuted, UiType.Caption);
        }

        _focus.DrawComponentChrome(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.custom.title"), _focus.Hint);
    }

    private async Task LoadAsync() {
        if (_host.Studio is null) {
            _lobbies = [];
            return;
        }

        _lobbies = await _host.Studio.FetchLobbiesAsync();
        _selected = 0;
    }

    private async Task CreateAsync() {
        ApplySetup();
        if (_host.Studio is { IsConnected: true }) {
            var id = await _host.Studio.CreateLobbyAsync(_host.Custom, _host.DataHash);
            if (!string.IsNullOrWhiteSpace(id)) {
                _host.OpenLobby(id);
                return;
            }
        }
    }

    private void ApplySetup() {
        var maps = _host.PlayableMaps().ToList();
        if (maps.Count > 0) {
            _host.Custom.MapId = maps[Math.Clamp(_map.Index, 0, maps.Count - 1)].Id;
        }

        _host.Custom.Privacy = _privacy.Index switch { 1 => "friends", 2 => "private", _ => "public" };
        _host.Custom.Kind = MatchKind.Custom;
    }

    private static Rectangle Row(int index) {
        return new Rectangle(96, 320 + index * 36, 1728, 32);
    }
}
