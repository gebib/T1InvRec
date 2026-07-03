using Microsoft.Xna.Framework;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;
using T1InvRec.Data.Prefs;
using T1InvRec.Data.Replays;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class ReplaysScreen : UiScreen {
    private const int MaxVisible = 20;
    private const int RowH = 32;
    private const int TableX = 48;
    private const int TableY = 196;
    private const int TableW = 1184;
    private const int DetailsX = 1256;
    private const int DetailsW = 616;
    private const int SearchY = 148;
    private const int TimelineY = 736;
    private const int TimelineH = 172;
    private const int ExpandedOvershoot = 16;
    private const int GraphHeaderH = 28;
    private const int GraphFooterH = 68;

    private readonly UiButton _back = new();
    private readonly UiButton _delete = new();
    private readonly UiButton _export = new();
    private readonly UiButton _play = new();
    private readonly UiButton _expand = new();
    private readonly UiButton _clearMarks = new();
    private readonly UiCycleField _keep = new();
    private readonly UiCycleField _map = new();
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot[] _rowSpots = Enumerable.Range(0, MaxVisible).Select(_ => new UiHotspot()).ToArray();
    private readonly UiScrollBar _scrollBar = new();
    private readonly UiTextField _search = new();
    private readonly UiTextField _suffix = new();
    private readonly UiCheckbox[] _playerBox = Enumerable.Range(0, ReplayCensus.MaxPlayers).Select(_ => new UiCheckbox()).ToArray();
    private readonly bool[] _playerOn = new bool[ReplayCensus.MaxPlayers];
    private readonly object _replayWheel = new();
    private readonly List<(Rectangle Bounds, string Name)> _nickHits = [];
    private readonly MenuHost _host;
    private IReadOnlyList<ReplayRecord> _all = [];
    private IReadOnlyList<ReplayRecord> _view = [];
    private string? _selectedId;
    private string? _hoverId;
    private string? _suffixSourceId;
    private string? _censusId;
    private int _highlightPlayer = -1;
    private int _scroll;
    private bool _wired;
    private bool _graphExpanded;
    private float? _scrubU;

    private static readonly Color InfantryLine = new(242, 201, 58);
    private static readonly Color VehicleLine = new(196, 204, 214);
    private static readonly Color BuildingLine = new(232, 110, 56);
    private const float GraphThickness = 1f;
    private const int TimelineThickness = 2;
    private static readonly Color GraphWell = new(10, 18, 26, 72);
    private static readonly Color GraphFrame = new(58, 80, 98, 150);
    private const int SuperweaponIcon = 44;
    private const int StampGap = 10;
    private const int ScrollGap = 6;

    public ReplaysScreen(MenuHost host) {
        _host = host;
        _play.Style = UiButtonStyle.Compact;
        _export.Style = UiButtonStyle.Compact;
        _delete.Style = UiButtonStyle.Compact;
        _expand.Style = UiButtonStyle.Compact;
        _clearMarks.Style = UiButtonStyle.Compact;
        _play.ActivateOnConfirm = true;
        _map.WheelScope = _map;
        _keep.WheelScope = _keep;
    }

    public override void OnEnter() {
        _search.Bounds = new Rectangle(48, SearchY, 420, 40);
        _search.Placeholder = _host.T("ui.replays.search");
        _search.MaxLength = 64;
        _map.Bounds = new Rectangle(484, 148, 360, 40);
        _keep.Bounds = new Rectangle(860, 148, 280, 40);
        _suffix.MaxLength = 48;
        _suffix.Placeholder = _host.T("ui.replays.name_placeholder");
        _back.Bounds = MenuLayout.CenterColumn(MenuLayout.FooterButtonY());
        if (!_wired) {
            _play.Clicked += Play;
            _export.Clicked += Export;
            _delete.Clicked += ConfirmDelete;
            _expand.Clicked += () => _graphExpanded = !_graphExpanded;
            _clearMarks.Clicked += ClearBookmarks;
            _back.Clicked += () => _host.TryBack();
            _suffix.Submitted += _ => CommitRename();
            _map.Changed += _ => {
                _scroll = 0;
                KeepSelection();
            };
            _keep.Changed += _ => {
                _scroll = 0;
                KeepSelection();
            };
            for (var i = 0; i < _rowSpots.Length; i++) {
                var visible = i;
                _rowSpots[i].Clicked += () => {
                    var index = visible + _scroll;
                    if (index >= 0 && index < _view.Count) {
                        ToggleLock(_view[index].Id);
                    }
                };
            }

            for (var i = 0; i < _playerBox.Length; i++) {
                var slot = i;
                _playerBox[i].Compact = true;
                _playerBox[i].Changed += on => _playerOn[slot] = on;
            }

            _wired = true;
        }

        _selectedId = null;
        Reload(null);
        _scroll = 0;
        if (_view.Count > 0) {
            _hoverId = _view[0].Id;
        } else {
            _hoverId = null;
        }

        _focus.Focus(_search);
    }

    public override bool TryEscape() {
        if (GraphOverlay()) {
            _graphExpanded = false;
            return true;
        }

        return _focus.TryLeaveScope();
    }

    public override void OnExit() {
        CommitRename();
        _host.ClearFocus();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _play.Text = _host.T("ui.replays.play");
        _export.Text = _host.T("ui.options.export");
        _delete.Text = _host.T("ui.replays.delete");
        _back.Text = _host.T("ui.common.back");
        _search.Placeholder = _host.T("ui.replays.search");
        _suffix.Placeholder = _host.T("ui.replays.name_placeholder");
        _map.Label = "";
        _keep.Label = "";
        _map.Options = MapFilterOptions();
        _keep.Options = [
            _host.T("ui.replays.filter.all"),
            _host.T("ui.replays.filter.kept"),
            _host.T("ui.replays.filter.auto")
        ];
        if (!GraphOverlay()) {
            _search.Update(context, input, previousInput);
            if (_search.Editing) {
                _host.Focus(_search);
            } else if (ReferenceEquals(_host.FocusedField, _search)) {
                _host.ClearFocus();
            }
        }

        ApplyFilter();
        KeepSelection();
        var locked = Locked();
        var inspected = Inspected();
        _play.Disabled = locked is null;
        _export.Disabled = locked is null;
        _delete.Disabled = locked is null;
        _suffix.Visible = false;
        if (locked is null) {
            _graphExpanded = false;
        }

        var expanded = GraphOverlay();
        _expand.Visible = locked is not null;
        _expand.Text = _graphExpanded ? _host.T("ui.replays.graph_minimize") : _host.T("ui.replays.graph_expand");
        _clearMarks.Text = _host.T("ui.replays.graph_clear_bookmark");
        _clearMarks.Visible = locked is not null && ReplayCatalog.BookmarkTimes(locked).Count > 0;
        _play.Visible = !expanded;
        _export.Visible = !expanded;
        _delete.Visible = !expanded;
        _back.Visible = !expanded;
        var timeline = TimelinePanel();
        var details = DetailsPanel();
        _play.Bounds = new Rectangle(details.X + 16, details.Bottom - 52, 188, 44);
        _export.Bounds = new Rectangle(details.X + 214, details.Bottom - 52, 188, 44);
        _delete.Bounds = new Rectangle(details.X + 412, details.Bottom - 52, 188, 44);
        if (expanded) {
            UiFit.Apply(context, _play, _export, _delete);
        } else {
            UiFit.Apply(context, _play, _export, _delete, _back);
        }

        var expandSlot = new Rectangle(timeline.Right - 136, timeline.Y + 4, 124, 26);
        _expand.Bounds = UiFit.FitInSlot(expandSlot, UiFit.ButtonWidth(context, _expand));
        if (_clearMarks.Visible) {
            var clearW = Math.Max(120, UiFit.ButtonWidth(context, _clearMarks));
            var clearSlot = new Rectangle(_expand.Bounds.X - 8 - clearW, timeline.Y + 4, clearW, 26);
            _clearMarks.Bounds = UiFit.FitInSlot(clearSlot, UiFit.ButtonWidth(context, _clearMarks));
        }

        MenuChrome.UpdateGlobe(context, _host, input, previousInput);

        if (locked?.Id != _suffixSourceId) {
            _suffixSourceId = locked?.Id;
            _suffix.Text = locked is null ? "" : locked.TitleSuffix ?? "";
        }

        _suffix.Placeholder = _host.T("ui.replays.name_placeholder");
        var stampW = inspected is null ? 0 : StampBlockWidth(context, inspected.RecordedUtc);
        _suffix.Bounds = new Rectangle(details.X + 16 + stampW, details.Y + 36, Math.Max(80, details.Width - 32 - stampW), 32);
        LayoutPlayerBoxes(inspected, context);

        var visible = VisibleCount();
        _scrollBar.Track = ScrollTrack();
        if (!expanded) {
            _scroll = _scrollBar.Update(_scroll, visible, _view.Count, input, previousInput);
        }

        var targets = new List<IUiFocusTarget>();
        if (!expanded) {
            targets.Add(_search);
            targets.Add(_map);
            targets.Add(_keep);
        }

        for (var i = 0; i < _rowSpots.Length; i++) {
            var index = i + _scroll;
            _rowSpots[i].Bounds = RowRect(i);
            _rowSpots[i].WheelScope = _replayWheel;
            _rowSpots[i].GroupBounds = TablePanel();
            _rowSpots[i].Visible = !expanded && i < visible && index < _view.Count;
            if (_rowSpots[i].Visible) {
                targets.Add(_rowSpots[i]);
            }
        }

        if (!GraphOverlay()) {
            foreach (var hit in _nickHits) {
                _host.Social.AddNick(hit.Bounds, hit.Name);
            }
        }

        foreach (var box in _playerBox) {
            if (box.Visible) {
                targets.Add(box);
            }
        }

        if (_clearMarks.Visible) {
            targets.Add(_clearMarks);
        }

        if (_expand.Visible) {
            targets.Add(_expand);
        }

        if (!expanded) {
            if (_play.Visible) {
                targets.Add(_play);
            }

            if (_export.Visible) {
                targets.Add(_export);
            }

            if (_delete.Visible) {
                targets.Add(_delete);
            }

            if (_back.Visible) {
                targets.Add(_back);
            }
        }

        var focusedVisible = -1;
        var pointerOnList = false;
        string? pointerRowId = null;
        if (!expanded) {
            for (var i = 0; i < _rowSpots.Length; i++) {
                if (_rowSpots[i].Focused) {
                    focusedVisible = i;
                }
            }

            for (var i = 0; i < _rowSpots.Length; i++) {
                if (_rowSpots[i].Visible && _rowSpots[i].Bounds.Contains(input.DesignPosition)) {
                    pointerOnList = true;
                    var index = i + _scroll;
                    if (index >= 0 && index < _view.Count) {
                        pointerRowId = _view[index].Id;
                    }

                    break;
                }
            }
        }

        var entered = !expanded && _focus.Entered(_replayWheel);
        var keySteps = entered ? UiNav.ArrowVerticalSteps(input, previousInput) : 0;
        var wheelSteps = pointerOnList ? -UiNav.Notches(input.WheelDelta) : 0;
        if (wheelSteps == 0 && pointerOnList) {
            wheelSteps = UiNav.Notches(input.HorizontalWheelDelta);
        }

        var stayInList = false;
        var nextIndex = focusedVisible >= 0 ? focusedVisible + _scroll : 0;
        var nextScroll = _scroll;
        if (focusedVisible >= 0 && keySteps != 0) {
            stayInList = UiNav.TryStepVisible(
                focusedVisible,
                _scroll,
                visible,
                _view.Count,
                keySteps,
                out nextIndex,
                out nextScroll,
                wrap: false);
        } else if (pointerOnList && wheelSteps != 0) {
            if (entered && focusedVisible >= 0) {
                stayInList = UiNav.TryStepVisible(
                    focusedVisible,
                    _scroll,
                    visible,
                    _view.Count,
                    wheelSteps,
                    out nextIndex,
                    out nextScroll);
            } else {
                _scroll = Math.Clamp(_scroll + wheelSteps, 0, Math.Max(0, _view.Count - visible));
            }
        }

        if (stayInList) {
            _scroll = nextScroll;
            if (nextIndex >= 0 && nextIndex < _view.Count) {
                _hoverId = _view[nextIndex].Id;
            }
        }

        for (var i = 0; i < _rowSpots.Length; i++) {
            _rowSpots[i].CaptureVerticalArrows = entered && focusedVisible >= 0 && (stayInList || keySteps == 0);
        }

        // Player names stay on the timeline checkboxes. Details-panel nick hits are mouse-only
        // so Tab does not walk Created-by / Hosted-by / roster names with no obvious chrome.
        if (expanded) {
            var overlay = new List<IUiFocusTarget> { _host.Friends, _host.Globe };
            if (_expand.Visible) {
                overlay.Add(_expand);
            }

            if (_clearMarks.Visible) {
                overlay.Add(_clearMarks);
            }

            foreach (var box in _playerBox) {
                if (box.Visible) {
                    overlay.Add(box);
                }
            }

            _focus.Set(overlay);
        } else {
            _focus.Set(_host, [.. targets]);
        }

        if (stayInList) {
            var vis = nextIndex - _scroll;
            if (vis >= 0 && vis < visible) {
                _focus.Focus(_rowSpots[vis]);
            }
        }

        _focus.Update(input, previousInput, context);
        if (UiFocusList.ScopeArmedThisFrame && !expanded && _view.Count > 0) {
            _scroll = 0;
            _hoverId = _view[0].Id;
            _focus.Focus(_rowSpots[0]);
        }

        if (!expanded) {
            if (pointerRowId is not null) {
                _hoverId = pointerRowId;
            } else {
                for (var i = 0; i < _rowSpots.Length; i++) {
                    if (_rowSpots[i].Focused) {
                        var index = i + _scroll;
                        if (index >= 0 && index < _view.Count) {
                            _hoverId = _view[index].Id;
                        }
                    }
                }
            }
        }

        LayoutPlayerBoxes(Inspected(), context);

        if (!expanded) {
            _map.Update(context, input, previousInput);
            _keep.Update(context, input, previousInput);
        }

        foreach (var box in _playerBox) {
            box.Update(context, input, previousInput);
        }

        if (inspected is not null && input.SecondaryPressed(previousInput)) {
            var yours = YoursPlayerIndex(inspected);
            for (var i = 0; i < inspected.Players.Count && i < _playerBox.Length; i++) {
                if (i == yours || !_playerBox[i].Visible) {
                    continue;
                }

                if (_host.Social.TryOpenNick(input, previousInput, _playerBox[i].FocusBounds, inspected.Players[i].Name)) {
                    break;
                }
            }
        }

        _highlightPlayer = -1;
        for (var i = 0; i < _playerBox.Length; i++) {
            if (_playerBox[i].Visible && (_playerBox[i].Hovered || _playerBox[i].Focused)) {
                _highlightPlayer = i;
            }
        }

        _clearMarks.Update(context, input, previousInput);
        _expand.Update(context, input, previousInput);
        UpdateScrub(input, previousInput, locked, expanded);
        if (!expanded) {
            _play.Update(context, input, previousInput);
            _export.Update(context, input, previousInput);
            _delete.Update(context, input, previousInput);
            _back.Update(context, input, previousInput);
        }

        _host.Social.UpdateNicks(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var overlay = GraphOverlay();
        if (!overlay) {
            UiDraw.Text(context, _host.T("ui.replays.title"), new Vector2(48, 80), UiTheme.Text, UiType.Title);
            UiDraw.Text(context, _host.T("ui.replays.subtitle"), new Vector2(48, 112), UiTheme.TextMuted, UiType.Caption);
            _search.Draw(context);
            _map.Draw(context);
            _keep.Draw(context);

            var table = TablePanel();
            UiDraw.Panel(context, table, UiTheme.PanelSolid, UiTheme.Border);
            DrawHeader(context);
            if (_view.Count == 0) {
                UiDraw.Text(context, _host.T("ui.replays.empty"), new Vector2(table.X + 24, table.Y + 56), UiTheme.TextMuted, UiType.Body);
            }

            var visible = VisibleCount();
            for (var i = 0; i < visible; i++) {
                var index = i + _scroll;
                if (index >= _view.Count) {
                    break;
                }

                DrawRow(context, i, _view[index]);
            }

            _focus.DrawComponentChrome(context);
            _scrollBar.Track = ScrollTrack();
            _scrollBar.Draw(context, _scroll, visible, _view.Count);
            DrawDetails(context);
        }

        DrawTimeline(context);
        foreach (var box in _playerBox) {
            box.Draw(context);
        }

        _clearMarks.Draw(context);
        _expand.Draw(context);
        if (!overlay) {
            _play.Draw(context);
            _export.Draw(context);
            _delete.Draw(context);
            _back.Draw(context);
        }

        MenuChrome.Draw(context, _host, _host.T("ui.replays.title"), _focus.Hint);
    }

    private void DrawHeader(UiContext context) {
        var y = TableY + 10;
        UiDraw.Text(context, _host.T("ui.replays.col.name"), new Vector2(TableX + 16, y), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Text(context, _host.T("ui.replays.col.map"), new Vector2(TableX + 430, y), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Text(context, _host.T("ui.replays.col.length"), new Vector2(TableX + 700, y), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Text(context, _host.T("ui.replays.col.mode"), new Vector2(TableX + 820, y), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Text(context, _host.T("ui.replays.col.players"), new Vector2(TableX + 1000, y), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Fill(context, new Rectangle(TableX + 8, TableY + 34, RowWidth(), 1), UiTheme.Border);
    }

    private void DrawRow(UiContext context, int visible, ReplayRecord replay) {
        var row = RowRect(visible);
        var selected = replay.Id == _selectedId;
        var hovered = !selected && (
            replay.Id == _hoverId
            || _rowSpots[visible].Focused
            || (context.PointerLive && row.Contains(context.Pointer)));
        UiDraw.TableRow(context, row, selected, hovered);
        var body = selected ? UiTheme.Text : replay.Kept ? UiTheme.Text : UiTheme.TextMuted;
        var nameLeft = DrawStamp(context, replay.RecordedUtc, row.X + 8, row.Y + 6, replay.Kept);
        var nameMax = TableX + 418 - nameLeft;
        var suffix = (replay.TitleSuffix ?? "").Trim();
        if (suffix.Length > 0) {
            UiDraw.Text(context, UiDraw.FitDots(context, suffix, nameMax, UiType.Caption), new Vector2(nameLeft, row.Y + 6), body, UiType.Caption);
        }
        var place = ReplayCatalog.PlaceName(replay.MapId);
        var length = ReplayCatalog.FormatLength(replay.LengthSeconds, replay.LengthSeconds);
        var mode = _host.T(ReplayCatalog.ModeKey(replay.Mode));
        UiDraw.Text(context, place, new Vector2(TableX + 430, row.Y + 6), body, UiType.Caption);
        UiDraw.Text(context, length, new Vector2(TableX + 700, row.Y + 6), body, UiType.Caption);
        UiDraw.Text(context, mode, new Vector2(TableX + 820, row.Y + 6), body, UiType.Caption);
        var playersTitle = _host.T("ui.replays.col.players");
        var playersColW = Math.Max(48, (int)MathF.Ceiling(UiDraw.Measure(context, playersTitle, UiType.Caption).X));
        DrawPlayersSpectators(context, TableX + 1000, row.Y + 6, playersColW, replay, !selected && !replay.Kept);
    }

    private void DrawDetails(UiContext context) {
        var panel = DetailsPanel();
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Border);
        var replay = Inspected();
        if (replay is null) {
            return;
        }

        _nickHits.Clear();
        var x = panel.X + 16;
        DrawStamp(context, replay.RecordedUtc, x, panel.Y + 42, replay.Kept);
        var name = (replay.TitleSuffix ?? "").Trim();
        if (name.Length > 0) {
            UiDraw.Text(
                context,
                UiDraw.FitDots(context, name, _suffix.Bounds.Width, UiType.Caption),
                new Vector2(_suffix.Bounds.X, panel.Y + 42),
                UiTheme.Text,
                UiType.Caption);
        }
        var y = panel.Y + 76;
        var createdBy = UiDraw.FitDots(context, replay.HostName, 220, UiType.Caption);
        var createdLine = _host.T("ui.replays.created_by", createdBy);
        UiDraw.Text(context, createdLine, new Vector2(x, y), UiTheme.TextMuted, UiType.Caption);
        AddNickHit(NickInLine(context, new Vector2(x, y), createdLine, createdBy), replay.HostName);
        y += 28;

        var hostName = UiDraw.FitDots(context, replay.HostName, 160, UiType.Caption);
        var hostLabel = string.IsNullOrWhiteSpace(replay.HostClan)
            ? hostName
            : "[" + UiDraw.FitDots(context, replay.HostClan, 80, UiType.Caption) + "] " + hostName;
        var settingsH = 5 * 22;
        var playerRows = Math.Max(1, (int)Math.Ceiling(ReplayCatalog.RosterOrder(replay.Players, replay.HostName).Count / 4f));
        var playersH = 22 + playerRows * 40;
        var used = (y - panel.Y) + 24 + playersH + 8 + settingsH + 8 + 52;
        var mapH = Math.Clamp(panel.Height - used, 64, 140);
        var mapBox = new Rectangle(x, y, panel.Width - 32, mapH);
        DrawMapPreview(context, mapBox, replay);
        y = mapBox.Bottom + 12;

        var hostedLine = _host.T("ui.replays.players_hosted", hostLabel);
        UiDraw.Text(context, hostedLine, new Vector2(x, y), UiTheme.TextAmber, UiType.Caption);
        AddNickHit(NickInLine(context, new Vector2(x, y), hostedLine, hostName), replay.HostName);
        y += 24;
        DrawPlayers(context, replay, x, y);
        y += playersH;

        DrawSetting(context, x, y, _host.T("ui.options.super_weapons"), SuperWeaponValue(replay), replay.SuperWeapons > 0);
        DrawSetting(context, x, y + 22, _host.T("ui.options.supply_crates"), replay.SupplyCrates ? _host.T("ui.common.on") : _host.T("ui.common.off"), replay.SupplyCrates);
        DrawSetting(context, x, y + 44, _host.T("ui.options.cc_repair"), replay.CommandCenterRepair ? _host.T("ui.common.on") : _host.T("ui.common.off"), replay.CommandCenterRepair);
        DrawSetting(context, x, y + 66, _host.T("ui.options.win_condition"), _host.T(ReplayCatalog.VictoryKey(replay.Victory)), true);
        var speed = GameplayOptions.ClampSpeed(replay.GameSpeed);
        var speedText = speed > 0 ? "+" + speed + "x" : speed + "x";
        DrawSetting(context, x, y + 88, _host.T("ui.skirmish.speed"), speedText, true);
    }

    private void DrawPlayers(UiContext context, ReplayRecord replay, int x, int y) {
        var cols = 4;
        var w = (DetailsW - 32 - 12) / cols;
        var h = 36;
        var cells = ReplayCatalog.RosterOrder(replay.Players, replay.HostName);
        for (var slot = 0; slot < cells.Count; slot++) {
            var cell = new Rectangle(x + (slot % cols) * (w + 4), y + (slot / cols) * (h + 4), w, h);
            var playerIndex = cells[slot];
            var occupied = playerIndex >= 0 && playerIndex < replay.Players.Count;
            var lit = occupied && (playerIndex == _highlightPlayer || _playerOn[playerIndex]);
            UiDraw.TableRow(context, cell, false);
            if (lit) {
                UiDraw.Border(context, cell, SlotColor(replay.Players[playerIndex].ColorIndex));
            }

            if (!occupied) {
                continue;
            }

            var player = replay.Players[playerIndex];
            Enum.TryParse(player.Faction, true, out FactionId faction);
            if (faction == FactionId.None) {
                faction = FactionId.NAAF;
            }

            var emblem = context.MenuContent?.Emblem(faction, false, false);
            if (emblem is not null) {
                UiDraw.Texture(context, emblem, new Rectangle(cell.X + 4, cell.Y + 4, 28, 28));
            }

            var rank = context.MenuContent?.Rank(Math.Clamp(player.RankLevel, 0, RankCatalog.MaxLevel));
            if (rank is not null) {
                UiDraw.Texture(context, rank, new Rectangle(cell.X + 34, cell.Y + 4, 16, 16));
            }

            var tint = SlotColor(player.ColorIndex);
            UiDraw.Fill(context, new Rectangle(cell.X + 34, cell.Y + 22, 16, 8), tint);
            var nameMax = cell.Right - (cell.X + 54) - 6;
            UiDraw.Text(context, UiDraw.FitDots(context, player.Name, nameMax, UiType.Caption), new Vector2(cell.X + 54, cell.Y + 4), tint, UiType.Caption);
            AddNickHit(new Rectangle(cell.X + 54, cell.Y, Math.Max(12, nameMax + 6), cell.Height), player.Name);
            if (!string.IsNullOrWhiteSpace(player.Clan)) {
                UiDraw.Text(context, "[" + UiDraw.FitDots(context, player.Clan, nameMax, UiType.Caption) + "]", new Vector2(cell.X + 54, cell.Y + 18), Color.Lerp(tint, UiTheme.TextMuted, 0.35f), UiType.Caption);
            }
        }
    }

    private void DrawTimeline(UiContext context) {
        var bounds = TimelinePanel();
        UiDraw.Panel(context, bounds, UiTheme.PanelSolid, UiTheme.Border);
        var replay = Inspected();
        const int legendW = 420;
        var legendX = bounds.X + (bounds.Width - legendW) / 2;
        var title = replay is null
            ? _host.T("ui.replays.timeline")
            : _host.T("ui.replays.timeline_named", ReplayCatalog.DisplayName(replay));
        UiDraw.Text(context, UiDraw.FitDots(context, title, legendX - bounds.X - 24, UiType.Caption), new Vector2(bounds.X + 16, bounds.Y + 6), UiTheme.TextAmber, UiType.Caption);
        UiDraw.Fill(context, new Rectangle(legendX - 6, bounds.Y + 4, legendW + 12, 20), UiTheme.PanelSolid);
        DrawCensusLegend(context, new Rectangle(legendX, bounds.Y + 6, legendW, 18));

        var graph = GraphPlot();
        var baseline = graph.Bottom;
        UiDraw.Fill(context, graph, GraphWell);
        UiDraw.Border(context, graph, GraphFrame);
        var length = Math.Max(1, replay?.LengthSeconds ?? 1);
        var yMax = 0;
        if (replay is not null) {
            var series = ReplayCensus.For(replay);
            var shown = series.Where(TeamGraphsOn).ToList();
            var peak = ReplayCensus.MaxValue(series);
            yMax = Math.Clamp((int)MathF.Ceiling(peak - 0.001f), 0, ReplayCensus.MaxAxis);
            var scale = Math.Max(1, yMax);
            foreach (var row in shown) {
                DrawCensusLine(context, graph, row.Times, row.Infantry, length, scale, InfantryLine, GraphThickness);
                DrawCensusLine(context, graph, row.Times, row.Vehicles, length, scale, VehicleLine, GraphThickness);
                DrawCensusLine(context, graph, row.Times, row.Buildings, length, scale, BuildingLine, GraphThickness);
            }
        }

        DrawYAxis(context, graph, yMax);
        UiDraw.Fill(context, new Rectangle(graph.X, baseline, graph.Width, TimelineThickness), UiTheme.Cyan);
        var marks = ReplayCatalog.TimelineMarks(length);
        var labels = new string[marks.Length];
        var widths = new int[marks.Length];
        for (var i = 0; i < marks.Length; i++) {
            labels[i] = ReplayCatalog.FormatLength(marks[i], length);
            widths[i] = (int)MathF.Ceiling(UiDraw.Measure(context, labels[i], UiType.Caption).X);
        }

        var showLabel = ReplayCatalog.TimelineLabelMask(marks, length, graph.Width, widths);
        for (var i = 0; i < marks.Length; i++) {
            var seconds = marks[i];
            var u = seconds / (float)length;
            var px = graph.X + (int)MathF.Round(graph.Width * u);
            var hour = ReplayCatalog.IsHourMark(seconds);
            var h = hour || seconds == 0 || seconds == length ? 8 : 5;
            UiDraw.Fill(context, new Rectangle(px, baseline + TimelineThickness, 1, h), hour ? UiTheme.Cyan : UiTheme.CyanSoft);
            if (!showLabel[i]) {
                continue;
            }

            var box = ReplayCatalog.TimelineLabelBox(seconds, length, graph.Width, widths[i]);
            UiDraw.Text(
                context,
                labels[i],
                new Vector2(graph.X + box.Left, baseline + 12),
                hour ? UiTheme.CyanSoft : UiTheme.TextMuted,
                UiType.Caption);
        }

        if (replay is not null) {
            foreach (var ev in replay.SuperWeaponEvents ?? []) {
                var u = Math.Clamp(ev.TimeSeconds / length, 0f, 1f);
                var cx = graph.X + graph.Width * u;
                var mark = SlotColor(ReplayCatalog.DeployColorIndex(replay, ev));
                var px = (int)MathF.Round(cx);
                UiDraw.Fill(context, new Rectangle(px, graph.Y + 1, 1, Math.Max(1, baseline - graph.Y - 1)), mark * 0.28f);
                var center = new Vector2(cx, baseline + TimelineThickness);
                UiDraw.SoftDisc(context, center, 7.2f, mark * 0.45f);
                UiDraw.SoftDisc(context, center, 5.1f, mark);
                var half = SuperweaponIcon / 2;
                var icon = new Rectangle((int)MathF.Round(cx) - half, baseline - SuperweaponIcon - 2, SuperweaponIcon, SuperweaponIcon);
                var stem = ReplayCatalog.IconStem(ev.WeaponId);
                var tex = context.MenuContent?.Superweapon(stem);
                if (tex is not null) {
                    UiDraw.Texture(context, tex, icon);
                }
            }

            if (GraphOverlay()) {
                var playerColor = PlayerScrubColor(replay);
                foreach (var mark in ReplayCatalog.BookmarkTimes(replay)) {
                    DrawScrubLine(context, graph, baseline, mark / length, length, playerColor * 0.85f, pinned: true);
                }

                if (_scrubU is float u) {
                    DrawScrubLine(context, graph, baseline, u, length, playerColor, pinned: false);
                }
            }
        }
    }

    private void DrawScrubLine(UiContext context, Rectangle graph, int baseline, float u, float length, Color color, bool pinned) {
        u = Math.Clamp(u, 0f, 1f);
        var px = graph.X + (int)MathF.Round(graph.Width * u);
        var h = Math.Max(1, baseline - graph.Y - 1);
        UiDraw.Fill(context, new Rectangle(px, graph.Y + 1, 1, h), color);
        var tickH = pinned ? 8 : 6;
        UiDraw.Fill(context, new Rectangle(px, baseline + TimelineThickness, 1, tickH), color);
        var label = ReplayCatalog.FormatLength((int)MathF.Round(u * length), (int)length);
        var tw = (int)MathF.Ceiling(UiDraw.Measure(context, label, UiType.Caption).X);
        var labelW = tw + 8;
        var labelX = Math.Clamp(px - labelW / 2, graph.X, graph.Right - labelW);
        var labelY = baseline + 12;
        var pill = new Rectangle(labelX, labelY, labelW, 16);
        UiDraw.Fill(context, pill, new Color(10, 18, 26, 210));
        UiDraw.TextCentered(context, label, pill, color, UiType.Caption);
    }

    private void UpdateScrub(UiInputSnapshot input, UiInputSnapshot previousInput, ReplayRecord? locked, bool expanded) {
        _scrubU = null;
        if (!expanded || locked is null) {
            return;
        }

        var graph = GraphPlot();
        var hit = new Rectangle(graph.X, graph.Y, graph.Width, graph.Height + 28);
        if (!input.PointerOver(hit) || PointerOnGraphChrome(input)) {
            return;
        }

        _scrubU = Math.Clamp((input.DesignPosition.X - graph.X) / (float)Math.Max(1, graph.Width), 0f, 1f);
        if (!input.PrimaryPressed(previousInput)) {
            return;
        }

        var seconds = _scrubU.Value * Math.Max(1, locked.LengthSeconds);
        if (ReplayCatalog.AddBookmark(locked, seconds, locked.LengthSeconds)) {
            Store()?.Save(locked);
        }
    }

    private bool PointerOnGraphChrome(UiInputSnapshot input) {
        if (_expand.Visible && input.PointerOver(_expand.FocusBounds)) {
            return true;
        }

        if (_clearMarks.Visible && input.PointerOver(_clearMarks.FocusBounds)) {
            return true;
        }

        if (MenuChrome.HitsHeaderButton(input.DesignPosition)) {
            return true;
        }

        foreach (var box in _playerBox) {
            if (box.Visible && input.PointerOver(box.FocusBounds)) {
                return true;
            }
        }

        return false;
    }

    private void ClearBookmarks() {
        var replay = Locked();
        if (replay is null || !ReplayCatalog.ClearBookmarks(replay)) {
            return;
        }

        Store()?.Save(replay);
    }

    private Rectangle GraphPlot() {
        var bounds = TimelinePanel();
        var graphH = Math.Max(76, bounds.Height - GraphHeaderH - GraphFooterH);
        return new Rectangle(bounds.X + 56, bounds.Y + GraphHeaderH, bounds.Width - 104, graphH);
    }

    private static void DrawCensusLine(
        UiContext context,
        Rectangle graph,
        float[] times,
        float[] values,
        float length,
        float max,
        Color color,
        float thickness) {
        if (times.Length == 0 || values.Length == 0) {
            return;
        }

        var points = new List<Vector2>(values.Length);
        var count = Math.Min(times.Length, values.Length);
        var height = graph.Height - 4;
        for (var i = 0; i < count; i++) {
            var u = Math.Clamp(times[i] / Math.Max(1f, length), 0f, 1f);
            var v = Math.Clamp(values[i] / max, 0f, 1f);
            points.Add(new Vector2(graph.X + graph.Width * u, graph.Bottom - height * v));
        }

        UiDraw.StraightPoly(context, points, color, thickness);
    }

    private static void DrawYAxis(UiContext context, Rectangle graph, int yMax) {
        UiDraw.Fill(context, new Rectangle(graph.X - 1, graph.Y, 1, graph.Height + 2), UiTheme.CyanSoft);
        if (yMax <= 0) {
            DrawYLabel(context, graph.X - 6, graph.Bottom - 12, "0");
            return;
        }

        var maxTicks = Math.Max(2, graph.Height / 26);
        var step = NiceYStep(yMax, maxTicks);
        var grid = new Color(UiTheme.Border.R, UiTheme.Border.G, UiTheme.Border.B, (byte)110);
        var top = new Color(UiTheme.CyanSoft.R, UiTheme.CyanSoft.G, UiTheme.CyanSoft.B, (byte)70);
        for (var value = 0; value <= yMax; value += step) {
            var t = value / (float)yMax;
            var y = graph.Bottom - (int)MathF.Round((graph.Height - 4) * t);
            UiDraw.Fill(context, new Rectangle(graph.X, y, graph.Width, 1), value == yMax ? top : grid);
            DrawYLabel(context, graph.X - 6, value == 0 ? graph.Bottom - 12 : y - 7, ReplayCensus.FormatAxis(value));
        }

        if (yMax % step != 0) {
            UiDraw.Fill(context, new Rectangle(graph.X, graph.Y, graph.Width, 1), top);
            DrawYLabel(context, graph.X - 6, graph.Y - 2, ReplayCensus.FormatAxis(yMax));
        }
    }

    private static int NiceYStep(int yMax, int maxTicks) {
        var raw = yMax / (float)Math.Max(1, maxTicks - 1);
        var exp = 1;
        while (exp * 10f < raw) {
            exp *= 10;
        }

        foreach (var mark in new[] { 1, 2, 5, 10 }) {
            var step = mark * exp;
            if (step >= raw) {
                return Math.Max(1, step);
            }
        }

        return Math.Max(1, exp * 10);
    }

    private static void DrawYLabel(UiContext context, int right, int y, string text) {
        UiDraw.TextRight(context, text, new Vector2(right, y), UiTheme.TextMuted, UiType.Caption);
    }

    private void DrawCensusLegend(UiContext context, Rectangle bounds) {
        var x = bounds.X;
        var y = bounds.Y + 4;
        DrawLegendSample(context, x, y, InfantryLine);
        UiDraw.Text(context, _host.T("ui.replays.census.infantry"), new Vector2(x + 28, y - 2), UiTheme.TextMuted, UiType.Caption);
        x += 140;
        DrawLegendSample(context, x, y, VehicleLine);
        UiDraw.Text(context, _host.T("ui.replays.census.vehicles"), new Vector2(x + 28, y - 2), UiTheme.TextMuted, UiType.Caption);
        x += 140;
        DrawLegendSample(context, x, y, BuildingLine);
        UiDraw.Text(context, _host.T("ui.replays.census.buildings"), new Vector2(x + 28, y - 2), UiTheme.TextMuted, UiType.Caption);
    }

    private static void DrawLegendSample(UiContext context, int x, int y, Color color) {
        UiDraw.StraightPoly(context, [new Vector2(x, y + 6), new Vector2(x + 22, y + 6)], color, GraphThickness);
    }

    private static Color SlotColor(int colorIndex) {
        var (r, g, b) = SlotPalette.Hex[Math.Clamp(colorIndex, 0, SlotPalette.Count - 1)];
        return new Color(r, g, b);
    }

    private static Color PlayerScrubColor(ReplayRecord replay) {
        var index = YoursPlayerIndex(replay);
        var roster = replay.Players ?? [];
        if (index >= 0 && index < roster.Count) {
            return SlotColor(roster[index].ColorIndex);
        }

        return SlotColor(SlotPalette.NaafIndex);
    }

    private static int DrawStamp(UiContext context, DateTimeOffset recordedUtc, int x, int y, bool kept) {
        var date = ReplayCatalog.DateText(recordedUtc);
        var time = ReplayCatalog.TimeText(recordedUtc);
        var dateColor = kept ? UiTheme.Stamp : Color.Lerp(UiTheme.Stamp, UiTheme.TextMuted, 0.35f);
        var timeColor = kept ? UiTheme.StampTime : Color.Lerp(UiTheme.StampTime, UiTheme.TextMuted, 0.35f);
        UiDraw.Text(context, date, new Vector2(x, y), dateColor, UiType.Caption);
        var dateW = (int)MathF.Ceiling(UiDraw.Measure(context, date, UiType.Caption).X);
        var timeX = x + dateW + StampGap;
        UiDraw.Text(context, time, new Vector2(timeX, y), timeColor, UiType.Caption);
        var timeW = (int)MathF.Ceiling(UiDraw.Measure(context, time, UiType.Caption).X);
        return timeX + timeW + StampGap;
    }

    private static int StampBlockWidth(UiContext context, DateTimeOffset recordedUtc) {
        var dateW = (int)MathF.Ceiling(UiDraw.Measure(context, ReplayCatalog.DateText(recordedUtc), UiType.Caption).X);
        var timeW = (int)MathF.Ceiling(UiDraw.Measure(context, ReplayCatalog.TimeText(recordedUtc), UiType.Caption).X);
        return dateW + StampGap + timeW + StampGap;
    }

    private static void DrawPlayersSpectators(UiContext context, int x, int y, int colW, ReplayRecord replay, bool muted) {
        var players = ReplayCatalog.PlayerCount(replay).ToString();
        var spectators = ReplayCatalog.SpectatorCount(replay).ToString();
        var pl = muted ? Color.Lerp(UiTheme.Green, UiTheme.TextMuted, 0.4f) : UiTheme.Green;
        var bar = muted ? UiTheme.TextMuted : UiTheme.Border;
        var sp = muted ? Color.Lerp(UiTheme.TextAmber, UiTheme.TextMuted, 0.35f) : UiTheme.TextAmber;
        var gap = 4;
        var countW = Math.Max(16, (int)MathF.Ceiling(UiDraw.Measure(context, "88", UiType.Caption).X));
        var barW = 8;
        var clusterW = countW + gap + barW + gap + countW;
        var left = x + Math.Max(0, (colW - clusterW) / 2);
        var playerNum = new Rectangle(left, y, countW, 14);
        var barBox = new Rectangle(playerNum.Right + gap, y, barW, 14);
        var specNum = new Rectangle(barBox.Right + gap, y, countW, 14);

        UiDraw.TextCentered(context, players, playerNum, pl, UiType.Caption);
        UiDraw.Fill(context, new Rectangle(barBox.X + barBox.Width / 2, y + 1, 1, 12), bar);
        UiDraw.TextCentered(context, spectators, specNum, sp, UiType.Caption);
    }

    private void DrawMapPreview(UiContext context, Rectangle box, ReplayRecord replay) {
        var key = ReplayCatalog.MapKey(replay.MapId);
        UiDraw.Fill(context, box, MapTint(key));
        UiDraw.Border(context, box, UiTheme.Cyan);
        var seats = new List<(int Position, int ColorIndex)>();
        var roster = replay.Players ?? [];
        for (var i = 0; i < roster.Count; i++) {
            seats.Add((ReplayCatalog.StartPosition(roster[i], i), roster[i].ColorIndex));
        }

        var map = new Rectangle(box.X + 4, box.Y + 4, box.Width - 8, Math.Max(28, box.Height - 26));
        UiMinimap.DrawSeats(context, map, SkirmishMapCatalog.PlayerSlotsFor(replay.MapId), seats);
        UiDraw.TextCentered(context, ReplayCatalog.PlaceName(replay.MapId), new Rectangle(box.X, box.Bottom - 22, box.Width, 20), UiTheme.Text, UiType.Caption);
    }

    private static Color MapTint(string key) {
        return key switch {
            "sk_1v1_dunes" => new Color(48, 36, 22),
            "sk_2v2_ridge" => new Color(42, 28, 24),
            "sk_2v2_harbor" => new Color(22, 36, 48),
            "sk_3v3_delta" => new Color(24, 42, 32),
            "sk_4v4_atoll" => new Color(20, 40, 44),
            _ => new Color(24, 38, 32)
        };
    }

    private void DrawSetting(UiContext context, int x, int y, string label, string value, bool on) {
        UiDraw.Text(context, label, new Vector2(x, y), UiTheme.TextMuted, UiType.Caption);
        UiDraw.TextRight(context, value, new Vector2(DetailsX + DetailsW - 16, y), on ? UiTheme.Green : UiTheme.Red, UiType.Caption);
    }

    private string SuperWeaponValue(ReplayRecord replay) {
        return replay.SuperWeapons switch {
            <= 0 => _host.T("ui.common.off"),
            >= 3 => _host.T("ui.replays.sw_all"),
            _ => _host.T("ui.options.super_level", replay.SuperWeapons)
        };
    }

    private void Reload(string? keepId) {
        var store = Store();
        store?.EnsureSamples();
        _all = store?.List() ?? [];
        _selectedId = keepId ?? _selectedId;
        ApplyFilter();
        KeepSelection();
        EnsureLockedVisible();
    }

    private ReplayStore? Store() {
        return _host.Replays;
    }

    private void ApplyFilter() {
        var q = (_search.Text ?? "").Trim();
        var mapIndex = _map.Index;
        var keepIndex = _keep.Index;
        var maps = SkirmishMapCatalog.All(_host.Pack);
        IEnumerable<ReplayRecord> rows = _all;
        if (keepIndex == 1) {
            rows = rows.Where(r => r.Kept);
        } else if (keepIndex == 2) {
            rows = rows.Where(r => !r.Kept);
        }

        if (mapIndex > 0 && mapIndex <= maps.Count) {
            var id = maps[mapIndex - 1].Id;
            rows = rows.Where(r => string.Equals(ReplayCatalog.MapKey(r.MapId), ReplayCatalog.MapKey(id), StringComparison.OrdinalIgnoreCase));
        }

        if (q.Length > 0) {
            rows = rows.Where(r => Matches(r, q));
        }

        _view = rows.ToList();
        if (_scroll > Math.Max(0, _view.Count - VisibleCount())) {
            _scroll = Math.Max(0, _view.Count - VisibleCount());
        }
    }

    private bool Matches(ReplayRecord replay, string q) {
        var name = ReplayCatalog.DisplayName(replay, ReplayCatalog.MapTitle(replay.MapId));
        var place = ReplayCatalog.PlaceName(replay.MapId);
        return name.Contains(q, StringComparison.OrdinalIgnoreCase)
               || place.Contains(q, StringComparison.OrdinalIgnoreCase)
               || replay.HostName.Contains(q, StringComparison.OrdinalIgnoreCase)
               || replay.HostClan.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private List<string> MapFilterOptions() {
        var options = new List<string> { _host.T("ui.replays.all_maps") };
        foreach (var map in SkirmishMapCatalog.All(_host.Pack)) {
            options.Add(map.Place);
        }

        return options;
    }

    private void KeepSelection() {
        if (_view.Count == 0) {
            _selectedId = null;
            _hoverId = null;
            return;
        }

        if (_selectedId is not null && _view.All(r => r.Id != _selectedId)) {
            _selectedId = null;
        }

        if (_hoverId is not null && _view.All(r => r.Id != _hoverId)) {
            _hoverId = null;
        }

        if (_hoverId is null && _view.Count > 0) {
            _hoverId = _selectedId ?? _view[0].Id;
        }
    }

    private void EnsureLockedVisible() {
        var index = LockedIndex();
        if (index < 0) {
            return;
        }

        if (index < _scroll) {
            _scroll = index;
        } else if (index >= _scroll + VisibleCount()) {
            _scroll = index - VisibleCount() + 1;
        }
    }

    private ReplayRecord? Locked() {
        return Find(_selectedId);
    }

    private ReplayRecord? Inspected() {
        return Locked() ?? Find(_hoverId);
    }

    private ReplayRecord? Find(string? id) {
        if (id is null) {
            return null;
        }

        return _view.FirstOrDefault(r => r.Id == id) ?? _all.FirstOrDefault(r => r.Id == id);
    }

    private int LockedIndex() {
        if (_selectedId is null) {
            return -1;
        }

        for (var i = 0; i < _view.Count; i++) {
            if (_view[i].Id == _selectedId) {
                return i;
            }
        }

        return -1;
    }

    private void ToggleLock(string id) {
        if (_selectedId == id) {
            CommitRename();
            _selectedId = null;
            return;
        }

        if (_selectedId is not null) {
            CommitRename();
        }

        _selectedId = id;
        _hoverId = id;
    }

    private void LayoutPlayerBoxes(ReplayRecord? replay, UiContext context) {
        var players = replay?.Players ?? [];
        var n = Math.Min(players.Count, _playerBox.Length);
        if (replay?.Id != _censusId) {
            _censusId = replay?.Id;
            var yours = YoursPlayerIndex(replay);
            for (var i = 0; i < _playerOn.Length; i++) {
                _playerOn[i] = i == yours;
                _playerBox[i].Checked = _playerOn[i];
            }
        }

        var panel = TimelinePanel();
        for (var i = 0; i < _playerBox.Length; i++) {
            _playerBox[i].Visible = false;
            _playerBox[i].Icon = null;
            _playerBox[i].Label = "";
            _playerBox[i].Swatch = null;
            _playerBox[i].LabelColor = null;
            _playerBox[i].Bounds = Rectangle.Empty;
        }

        if (n <= 0) {
            return;
        }

        var yoursIndex = YoursPlayerIndex(replay);
        var order = ReplayCatalog.RosterOrder(players, replay?.HostName);
        const int itemGap = 12;
        const int teamGap = 28;
        const int rowH = 28;

        for (var k = 0; k < order.Count; k++) {
            var i = order[k];
            var yours = i == yoursIndex;
            var player = players[i];
            var tint = SlotColor(player.ColorIndex);
            _playerBox[i].Visible = true;
            _playerBox[i].Compact = true;
            _playerBox[i].Swatch = tint;
            _playerBox[i].LabelColor = tint;
            _playerBox[i].Icon = null;
            var name = yours ? LocalPlayerName(player) : player.Name;
            _playerBox[i].Label = ReplayCatalog.NickLabel(name);
        }

        int RowWidth() {
            var total = 0;
            for (var k = 0; k < order.Count; k++) {
                if (k > 0) {
                    total += players[order[k]].Team != players[order[k - 1]].Team ? teamGap : itemGap;
                }

                total += _playerBox[order[k]].ContentWidth(context);
            }

            return total;
        }

        var x = panel.X + Math.Max(8, (panel.Width - RowWidth()) / 2);
        var y = panel.Bottom - 32;
        for (var k = 0; k < order.Count; k++) {
            var i = order[k];
            if (k > 0 && players[i].Team != players[order[k - 1]].Team) {
                x += teamGap;
            } else if (k > 0) {
                x += itemGap;
            }

            var w = _playerBox[i].ContentWidth(context);
            _playerBox[i].Bounds = new Rectangle(x, y, w, rowH);
            _playerBox[i].SyncHit(context);
            x += w;
        }
    }

    private bool TeamGraphsOn(ReplayCensusSeries row) {
        foreach (var index in row.PlayerIndexes) {
            if (index >= 0 && index < _playerOn.Length && _playerOn[index]) {
                return true;
            }
        }

        return false;
    }

    private static int YoursPlayerIndex(ReplayRecord? replay) {
        var players = replay?.Players;
        if (players is null || players.Count == 0) {
            return -1;
        }

        var host = (replay!.HostName ?? "").Trim();
        if (host.Length > 0) {
            for (var i = 0; i < players.Count; i++) {
                if (string.Equals(players[i].Name, host, StringComparison.OrdinalIgnoreCase)) {
                    return i;
                }
            }
        }

        return 0;
    }

    private void AddNickHit(Rectangle bounds, string? name) {
        if (bounds.Width <= 0 || string.IsNullOrWhiteSpace(name)) {
            return;
        }

        _nickHits.Add((bounds, name.Trim()));
    }

    private static Rectangle NickInLine(UiContext context, Vector2 origin, string text, string shown) {
        if (string.IsNullOrWhiteSpace(shown) || string.IsNullOrEmpty(text)) {
            return Rectangle.Empty;
        }

        var idx = text.IndexOf(shown, StringComparison.Ordinal);
        if (idx < 0) {
            idx = text.IndexOf(shown, StringComparison.OrdinalIgnoreCase);
        }

        if (idx < 0) {
            return Rectangle.Empty;
        }

        var prefix = idx == 0 ? "" : text[..idx];
        var prefixW = prefix.Length == 0 ? 0 : (int)MathF.Ceiling(UiDraw.Measure(context, prefix, UiType.Caption).X);
        var nameW = Math.Max(12, (int)MathF.Ceiling(UiDraw.Measure(context, text.Substring(idx, shown.Length), UiType.Caption).X));
        return new Rectangle((int)origin.X + prefixW, (int)origin.Y, nameW + 6, 20);
    }

    private string LocalPlayerName(ReplayPlayer player) {
        var nick = _host.Studio?.Nickname?.Trim();
        if (!string.IsNullOrWhiteSpace(nick)) {
            return nick;
        }

        var persona = _host.Steam?.PersonaName?.Trim();
        if (!string.IsNullOrWhiteSpace(persona)) {
            return persona;
        }

        return player.Name;
    }

    private void CommitRename() {
        var replay = Locked();
        var store = Store();
        if (replay is null || store is null || !_suffix.Visible) {
            return;
        }

        var before = replay.TitleSuffix ?? "";
        if (string.Equals((_suffix.Text ?? "").Trim(), before.Trim(), StringComparison.Ordinal)) {
            return;
        }

        ReplayCatalog.ApplySuffix(replay, _suffix.Text ?? "");
        store.Save(replay);
        _suffix.Text = replay.TitleSuffix ?? "";
        Reload(replay.Id);
    }

    private void Play() {
        var replay = Locked();
        if (replay is null) {
            return;
        }

        var setup = MatchSetup.DefaultSkirmish();
        setup.Kind = MatchKind.Replay;
        setup.MapId = SkirmishMapCatalog.Find(replay.MapId, _host.Pack).Id;
        _host.Launch(setup);
    }

    private void Export() {
        var replay = Locked();
        var store = Store();
        if (replay is null || store is null) {
            return;
        }

        var path = store.Export(replay);
        Reload(replay.Id);
        _host.Modal.Show(
            _host.T("ui.options.export"),
            _host.T("ui.replays.export_ok", Path.GetFileName(path)),
            (_host.T("ui.common.close"), () => _host.Modal.Hide()));
    }

    private void ConfirmDelete() {
        var replay = Locked();
        if (replay is null) {
            return;
        }

        var name = ReplayCatalog.DisplayName(replay, ReplayCatalog.MapTitle(replay.MapId));
        _host.Modal.Show(
            _host.T("ui.replays.delete_title"),
            _host.T("ui.replays.delete_body", name),
            (_host.T("ui.replays.delete"), DeleteSelected),
            (_host.T("ui.common.cancel"), () => _host.Modal.Hide()));
    }

    private void DeleteSelected() {
        var replay = Locked();
        var store = Store();
        if (replay is null || store is null) {
            return;
        }

        store.Delete(replay.Id);
        _host.Modal.Hide();
        _selectedId = null;
        _hoverId = _view.Where(r => r.Id != replay.Id).Select(r => r.Id).FirstOrDefault();
        Reload(null);
    }

    private static Rectangle TablePanel() {
        return new Rectangle(TableX, TableY, TableW, TimelineY - TableY - 8);
    }

    private static Rectangle DetailsPanel() {
        return new Rectangle(DetailsX, TableY, DetailsW, TimelineY - TableY - 8);
    }

    private bool GraphOverlay() {
        return _graphExpanded && Locked() is not null;
    }

    private Rectangle TimelinePanel() {
        if (GraphOverlay()) {
            var top = SearchY - ExpandedOvershoot;
            var bottom = UiContext.DesignHeight - UiTheme.FooterHeight;
            return new Rectangle(48, top, 1824, Math.Max(TimelineH, bottom - top));
        }

        return new Rectangle(48, TimelineY, 1824, TimelineH);
    }

    private static int VisibleCount() {
        return Math.Clamp((TablePanel().Height - 40) / RowH, 1, MaxVisible);
    }

    private static int RowWidth() {
        return TableW - 16 - UiDraw.ScrollWidth - ScrollGap;
    }

    private static Rectangle RowRect(int visible) {
        return new Rectangle(TableX + 8, TableY + 40 + visible * RowH, RowWidth(), RowH - 2);
    }

    private static Rectangle ScrollTrack() {
        var first = RowRect(0);
        var last = RowRect(VisibleCount() - 1);
        return new Rectangle(
            first.Right + ScrollGap,
            first.Y,
            UiDraw.ScrollWidth,
            Math.Max(1, last.Bottom - first.Y));
    }
}
