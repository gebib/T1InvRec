using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class ReplaysScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _delete = new();
    private readonly UiButton _export = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private readonly UiButton _watch = new();
    private readonly UiHotspot[] _rowSpots = Enumerable.Range(0, 20).Select(_ => new UiHotspot()).ToArray();
    private readonly object _replayWheel = new();
    private IReadOnlyList<MenuReplayRow> _rows = [];
    private int _selected;
    private bool _wired;

    public ReplaysScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _watch.Bounds = new Rectangle(520, 900, 240, 48);
        _export.Bounds = new Rectangle(780, 900, 240, 48);
        _delete.Bounds = new Rectangle(1040, 900, 240, 48);
        _back.Bounds = new Rectangle(1300, 900, 240, 48);
        if (!_wired) {
            _watch.Clicked += Watch;
            _export.Clicked += Export;
            _delete.Clicked += Delete;
            _back.Clicked += () => _host.TryBack();
            for (var i = 0; i < _rowSpots.Length; i++) {
                var row = i;
                _rowSpots[i].Clicked += () => {
                    if (row < _rows.Count) {
                        _selected = row;
                    }
                };
            }

            _wired = true;
        }

        _ = LoadAsync();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _watch.Text = _host.T("ui.replays.watch");
        _export.Text = _host.T("ui.options.export");
        _delete.Text = _host.T("ui.replays.delete");
        _back.Text = _host.T("ui.common.back");
        _watch.Disabled = _rows.Count == 0;
        _export.Disabled = _rows.Count == 0;
        _delete.Disabled = _rows.Count == 0;
        UiFit.Apply(context, _watch, _export, _delete, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        var targets = new List<IUiFocusTarget>();
        for (var i = 0; i < _rowSpots.Length; i++) {
            _rowSpots[i].Bounds = new Rectangle(80, 144 + i * 32, 1100, 30);
            _rowSpots[i].WheelScope = _replayWheel;
            _rowSpots[i].Visible = i < _rows.Count;
            if (_rowSpots[i].Visible) {
                targets.Add(_rowSpots[i]);
            }
        }

        targets.AddRange([_watch, _export, _delete, _back]);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput);
        for (var i = 0; i < _rowSpots.Length; i++) {
            if (_rowSpots[i].Focused && i < _rows.Count) {
                _selected = i;
            }
        }

        _watch.Update(context, input, previousInput);
        _export.Update(context, input, previousInput);
        _delete.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var table = new Rectangle(80, 120, 1100, 740);
        UiDraw.Panel(context, table, UiTheme.PanelSolid, UiTheme.Border);
        if (_rows.Count == 0) {
            UiDraw.Text(context, _host.T("ui.replays.empty"), new Vector2(table.X + 24, table.Y + 24), UiTheme.TextMuted, UiType.Callout);
        }

        for (var i = 0; i < _rows.Count; i++) {
            var color = _rowSpots[i].Focused ? UiTheme.CyanSoft : UiTheme.Text;
            UiDraw.Text(context, $"{_rows[i].MatchId}   {_rows[i].MapId}   {_rows[i].Playlist}   {_rows[i].Source}", new Vector2(table.X + 24, table.Y + 24 + i * 32), color, UiType.Small);
        }

        var mini = new Rectangle(1220, 120, 620, 420);
        UiDraw.Panel(context, mini, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.replays.players"), new Vector2(mini.X + 16, mini.Y + 16), UiTheme.Orange, UiType.Body);
        UiDraw.Text(context, _host.T("ui.replays.sw_events"), new Vector2(mini.X + 16, mini.Y + 200), UiTheme.Orange, UiType.Body);
        _watch.Draw(context);
        _export.Draw(context);
        _delete.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.replays.title"), "");
    }

    private async Task LoadAsync() {
        var local = _host.LocalReplayIds.Select(id => new MenuReplayRow {
            MatchId = id,
            MapId = "hilo_bay",
            Playlist = "local",
            Source = "disk"
        }).ToList();
        if (_host.Studio is { IsConnected: true }) {
            var remote = await _host.Studio.FetchReplayMetadataAsync();
            local.AddRange(remote);
        }

        _rows = local;
        _selected = 0;
    }

    private void Watch() {
        if (_rows.Count == 0) {
            return;
        }

        var setup = MatchSetup.DefaultSkirmish();
        setup.Kind = MatchKind.Replay;
        setup.MapId = string.IsNullOrEmpty(_rows[_selected].MapId) ? "hilo_bay" : _rows[_selected].MapId;
        _host.Launch(setup);
    }

    private void Export() {
        if (_rows.Count == 0) {
            return;
        }

        var dir = Path.Combine(AppContext.BaseDirectory, "replays");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, _rows[_selected].MatchId + ".export.txt"), _rows[_selected].MatchId);
    }

    private void Delete() {
        if (_rows.Count == 0) {
            return;
        }

        var next = _rows.Where((_, i) => i != _selected).ToList();
        _rows = next;
        _selected = Math.Clamp(_selected, 0, Math.Max(0, _rows.Count - 1));
    }
}
