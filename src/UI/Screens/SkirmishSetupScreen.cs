using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class SkirmishSetupScreen : UiScreen {
    private readonly UiTableGrid _table = new(448, 168, 204, 44, MatchSetup.MaxSlots, 260, 80, 72, 200, 148);

    private readonly UiButton _back = new();
    private readonly UiButton _load = new();
    private readonly UiButton _start = new();
    private readonly UiCycleField _sort = new();
    private readonly UiCycleField[] _kind = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _team = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _pos = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _faction = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _color = new UiCycleField[MatchSetup.MaxSlots];
    private readonly MenuHost _host;
    private string _shownMapId = SkirmishMapCatalog.DefaultId;
    private bool _mapHover;
    private bool _wired;
    private int _selectedRow;
    private int _focusCol;
    private readonly UiFocusList _focus = new();
    private readonly UiHotspot _mapSpot = new();

    public SkirmishSetupScreen(MenuHost host) {
        _host = host;
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _kind[i] = new UiCycleField { WheelScope = _table };
            _team[i] = new UiCycleField { WheelScope = _table };
            _pos[i] = new UiCycleField { WheelScope = _table };
            _faction[i] = new UiCycleField { WheelScope = _table };
            _color[i] = new UiCycleField { WheelScope = _table };
        }
    }

    public override void OnEnter() {
        _sort.LabelAbove = true;
        _sort.Label = _host.T("ui.skirmish.saves");
        _sort.Bounds = new Rectangle(48, 148, 400, 36);
        _sort.Options = [
            _host.T("ui.skirmish.sort.longest"),
            _host.T("ui.skirmish.sort.oldest"),
            _host.T("ui.skirmish.sort.newest")
        ];
        var footerY = MenuLayout.FooterButtonY();
        _load.Bounds = new Rectangle(48, footerY, 220, 48);
        _back.Bounds = new Rectangle(1320, footerY, 220, 48);
        _start.Bounds = new Rectangle(1560, footerY, 280, 48);
        _start.ActivateOnConfirm = true;
        _load.Disabled = true;
        var openOptions = OpenSlotOptions();
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _kind[i].Bounds = _table.Cell(i, 0);
            _team[i].Bounds = _table.Cell(i, 1);
            _pos[i].Bounds = _table.Cell(i, 2);
            _faction[i].Bounds = _table.Cell(i, 3);
            _color[i].Bounds = _table.Cell(i, 4);
            var tableChrome = new Rectangle(_table.X - 12, 100, _table.Width + 24, 840);
            _kind[i].GroupBounds = tableChrome;
            _team[i].GroupBounds = tableChrome;
            _pos[i].GroupBounds = tableChrome;
            _faction[i].GroupBounds = tableChrome;
            _color[i].GroupBounds = tableChrome;
            _kind[i].Options = i == 0 ? [_host.T("ui.skirmish.slot_you")] : openOptions;
            _team[i].Options = UnassignedThen(Enumerable.Range(0, SlotPalette.TeamCount).Select(SlotPalette.TeamLetter));
            _faction[i].Options = UnassignedThen(CampaignLocks.PlayableEmblems.Select(f => _host.T(CampaignLocks.NameKey(f))));
            _color[i].Options = UnassignedThen(Enumerable.Range(0, SlotPalette.Count).Select(_ => ""));
            _team[i].EmptyText = MatchSlotRules.UnassignedLabel;
            _pos[i].EmptyText = MatchSlotRules.UnassignedLabel;
            _faction[i].EmptyText = MatchSlotRules.UnassignedLabel;
            _color[i].EmptyText = MatchSlotRules.UnassignedLabel;
            var slot = i;
            _color[i].Swatch = idx => {
                if (idx <= 0) {
                    return Color.Transparent;
                }

                var (r, g, b) = SlotPalette.Hex[Math.Clamp(idx - 1, 0, SlotPalette.Count - 1)];
                return new Color(r, g, b);
            };
            _color[i].OptionAvailable = idx =>
                idx == 0 || (slot < _host.Skirmish.Slots.Count && MatchSlotRules.ColorFree(_host.Skirmish, slot, idx - 1));
            _pos[i].OptionAvailable = idx =>
                idx == 0 || (slot < _host.Skirmish.Slots.Count && MatchSlotRules.PositionFree(_host.Skirmish, slot, idx - 1));
        }

        BindToShownMap();
        if (!_wired) {
            _back.Clicked += () => _host.TryBack();
            _start.Clicked += Launch;
            for (var i = 0; i < MatchSetup.MaxSlots; i++) {
                var slot = i;
                _kind[i].Changed += _ => ApplyAndRepair(slot);
                _team[i].Changed += _ => ApplyAndRepair(slot);
                _pos[i].Changed += _ => ApplyAndRepair(slot);
                _faction[i].Changed += _ => ApplyAndRepair(slot);
                _color[i].Changed += _ => ApplyAndRepair(slot);
            }

            _mapSpot.Clicked += OpenMapPicker;
            _wired = true;
        }
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _load.Text = _host.T("ui.skirmish.load");
        _load.Hint = _host.T("ui.skirmish.load_disabled");
        _start.Text = _host.T("ui.common.start");
        _sort.Label = _host.T("ui.skirmish.saves");
        UiFit.Apply(context, _load, _back, _start);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);

        BindToShownMap();
        var mapRect = MapRect();
        _mapSpot.Bounds = mapRect;
        _mapHover = input.PointerOver(mapRect);
        RefreshPosOptions();
        var visible = VisibleSlots();
        _selectedRow = visible == 0 ? 0 : Math.Clamp(_selectedRow, 0, visible - 1);
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            var on = i < visible && i < _host.Skirmish.Slots.Count;
            _kind[i].Visible = on;
            _team[i].Visible = on;
            _pos[i].Visible = on;
            _faction[i].Visible = on;
            _color[i].Visible = on;
            if (!on) {
                continue;
            }

            var occupied = MatchSlotRules.Occupied(_host.Skirmish.Slots[i]);
            _kind[i].Disabled = i == 0;
            _kind[i].Dimmed = !occupied;
            _team[i].Disabled = !occupied;
            _pos[i].Disabled = !occupied;
            _faction[i].Disabled = !occupied;
            _color[i].Disabled = !occupied;
            _team[i].Dimmed = !occupied;
            _pos[i].Dimmed = !occupied;
            _faction[i].Dimmed = !occupied;
            _color[i].Dimmed = !occupied;
        }

        var report = MatchSlotRules.Evaluate(_host.Skirmish);
        _start.Disabled = !report.CanStart;
        _start.Hint = string.IsNullOrEmpty(report.HintKey) ? "" : _host.T(report.HintKey);
        _focus.Set(_host, FocusTargets(visible));
        _focus.Update(input, previousInput, context);
        SyncFocusRow();

        for (var i = 0; i < visible; i++) {
            _kind[i].Update(context, input, previousInput);
            _team[i].Update(context, input, previousInput);
            _pos[i].Update(context, input, previousInput);
            _faction[i].Update(context, input, previousInput);
            _color[i].Update(context, input, previousInput);
            if (input.DoubleClick && _table.Row(i).Contains(input.DesignPosition)) {
                _selectedRow = i;
                for (var col = 0; col < 5; col++) {
                    if (Cell(i, col).Bounds.Contains(input.DesignPosition) && !Cell(i, col).Disabled) {
                        Cell(i, col).OpenList();
                    }
                }
            }
        }

        _sort.Update(context, input, previousInput);
        _load.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
        _start.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Panel(context, new Rectangle(32, 100, 400, 840), UiTheme.PanelSolid, UiTheme.Border);
        _sort.Draw(context);
        UiDraw.Text(context, _host.T("ui.skirmish.saves_empty"), new Vector2(48, 200), UiTheme.TextMuted, UiType.Small);

        var visible = VisibleSlots();
        _table.SetVisibleRows(visible);
        var tableH = Math.Max(160, _table.RowY - 100 + visible * _table.RowHeight + 20);
        var tablePanel = new Rectangle(_table.X - 12, 100, _table.Width + 24, tableH);
        UiDraw.Panel(context, tablePanel, UiTheme.PanelSolid, UiTheme.Border);
        DrawHeader(context, 0, "ui.skirmish.player");
        DrawHeader(context, 1, "ui.skirmish.team");
        DrawHeader(context, 2, "ui.skirmish.pos");
        DrawHeader(context, 3, "ui.skirmish.faction");
        DrawHeader(context, 4, "ui.skirmish.color");
        _table.Draw(context);

        for (var i = 0; i < visible; i++) {
            var occupied = i < _host.Skirmish.Slots.Count && MatchSlotRules.Occupied(_host.Skirmish.Slots[i]);
            if (!occupied) {
                UiDraw.Fill(context, _table.Row(i), new Color(10, 14, 22, 230));
            }

            var cellFocused = false;
            for (var col = 0; col < 5; col++) {
                if (Cell(i, col).Focused) {
                    cellFocused = true;
                    break;
                }
            }

            if (cellFocused) {
                UiDraw.Border(context, _table.Row(i), UiTheme.CyanSoft);
            }

            _kind[i].Draw(context);
            _team[i].Draw(context);
            _pos[i].Draw(context);
            _faction[i].Draw(context);
            _color[i].Draw(context);
        }

        var details = new Rectangle(1248, 100, 640, 840);
        UiDraw.Panel(context, details, UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.skirmish.map_details"), new Vector2(details.X + 16, details.Y + 12), UiTheme.Orange, UiType.Callout);
        var mapRect = MapRect();
        UiDraw.Fill(context, mapRect, UiTheme.BgRaised);
        if (_mapHover || _mapSpot.Focused) {
            UiDraw.OrangeEdge(context, mapRect);
        } else {
            UiDraw.Border(context, mapRect, UiTheme.Border);
        }

        DrawMinimap(context, mapRect);
        var map = ShownMap();
        UiDraw.Text(context, map.DisplayName, new Vector2(details.X + 16, mapRect.Bottom + 16), UiTheme.Text, UiType.Body);
        UiDraw.Text(context, $"{map.Width}×{map.Height}  {map.Biome}  {map.PlayerSlots} {_host.T("ui.skirmish.players")}", new Vector2(details.X + 16, mapRect.Bottom + 48), UiTheme.CyanSoft, UiType.Small);
        UiDraw.Text(context, _host.T("ui.skirmish.click_map"), new Vector2(details.X + 16, mapRect.Bottom + 80), UiTheme.TextMuted, UiType.Caption);

        _load.Draw(context);
        _back.Draw(context);
        _focus.DrawComponentChrome(context);
        _start.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.skirmish.title"), _start.Hint);
    }

    public override bool TryEscape() {
        return _focus.TryLeaveScope();
    }

    private IUiFocusTarget[] FocusTargets(int visible) {
        var items = new List<IUiFocusTarget> { _sort };
        for (var i = 0; i < visible; i++) {
            for (var col = 0; col < 5; col++) {
                var cell = Cell(i, col);
                if (cell.CanFocus) {
                    items.Add(cell);
                }
            }
        }

        items.Add(_load);
        items.Add(_back);
        items.Add(_start);
        items.Add(_mapSpot);
        return [.. items];
    }

    private void SyncFocusRow() {
        var current = _focus.Current;
        var visible = VisibleSlots();
        for (var i = 0; i < visible; i++) {
            for (var col = 0; col < 5; col++) {
                if (ReferenceEquals(current, Cell(i, col))) {
                    _selectedRow = i;
                    _focusCol = col;
                    return;
                }
            }
        }
    }

    private UiCycleField Cell(int row, int col) {
        return col switch {
            1 => _team[row],
            2 => _pos[row],
            3 => _faction[row],
            4 => _color[row],
            _ => _kind[row]
        };
    }

    private List<string> OpenSlotOptions() {
        var options = new List<string> { _host.T("ui.skirmish.slot_open") };
        foreach (var difficulty in AiDifficultyCatalog.All) {
            options.Add(_host.T(AiDifficultyCatalog.NameKey(difficulty)));
        }

        return options;
    }

    private void DrawHeader(UiContext context, int col, string key) {
        UiDraw.TextCentered(context, _host.T(key), _table.Header(col), UiTheme.TextAmber, UiType.Caption);
    }

    private void OpenMapPicker() {
        var maps = SkirmishMapCatalog.All(_host.Pack);
        var names = maps.Select(m => m.DisplayName).ToList();
        var current = Math.Max(0, maps.ToList().FindIndex(m => m.Id == _shownMapId));
        _host.Modal.ShowList(
            _host.T("ui.skirmish.pick_map"),
            names,
            current,
            index => {
                var picked = maps[Math.Clamp(index, 0, maps.Count - 1)];
                _shownMapId = picked.Id;
                BindToShownMap();
            },
            okLabel: _host.T("ui.common.confirm"),
            cancelLabel: _host.T("ui.common.cancel"));
    }

    private void BindToShownMap() {
        var map = ShownMap();
        _shownMapId = map.Id;
        if (_host.Skirmish.MapId != map.Id || _host.Skirmish.PlayerSlots != map.PlayerSlots || _host.Skirmish.Slots.Count != map.PlayerSlots) {
            SkirmishMapCatalog.Apply(_host.Skirmish, map);
        }

        RefreshPosOptions();
        var n = map.PlayerSlots;
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            var on = i < n && i < _host.Skirmish.Slots.Count;
            _kind[i].Visible = on;
            _team[i].Visible = on;
            _pos[i].Visible = on;
            _faction[i].Visible = on;
            _color[i].Visible = on;
            if (on) {
                SyncRowFromSlot(i);
            }
        }
    }

    private void RefreshPosOptions() {
        var n = VisibleSlots();
        var labels = UnassignedThen(Enumerable.Range(1, Math.Max(2, n)).Select(v => v.ToString()));
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _pos[i].Options = labels;
        }
    }

    private static List<string> UnassignedThen(IEnumerable<string> rest) {
        var options = new List<string> { MatchSlotRules.UnassignedLabel };
        options.AddRange(rest);
        return options;
    }

    private void ApplyAndRepair(int i) {
        if (i < 0 || i >= _host.Skirmish.Slots.Count) {
            return;
        }

        ApplyRow(i);
        MatchSlotRules.Repair(_host.Skirmish);
        RefreshPosOptions();
        for (var s = 0; s < _host.Skirmish.Slots.Count; s++) {
            SyncRowFromSlot(s);
        }
    }

    private void SyncRowFromSlot(int i) {
        if (i < 0 || i >= _host.Skirmish.Slots.Count) {
            return;
        }

        var slot = _host.Skirmish.Slots[i];
        _kind[i].Index = i == 0 ? 0 : AiDifficultyCatalog.PlayerColumnIndex(slot);
        _team[i].Index = slot.Team >= 1 ? slot.Team : 0;
        _pos[i].Index = slot.Position >= 0 ? slot.Position + 1 : 0;
        var factionIndex = Array.IndexOf(CampaignLocks.PlayableEmblems, slot.Faction);
        _faction[i].Index = factionIndex >= 0 ? factionIndex + 1 : 0;
        _color[i].Index = slot.ColorIndex >= 0 ? slot.ColorIndex + 1 : 0;
    }

    private void ApplyRow(int i) {
        var slot = _host.Skirmish.Slots[i];
        var wasOccupied = MatchSlotRules.Occupied(slot);
        if (i == 0) {
            slot.Kind = MatchSlotKind.Human;
        } else {
            AiDifficultyCatalog.ApplyPlayerColumn(slot, _kind[i].Index);
        }

        if (i != 0 && !MatchSlotRules.Occupied(slot)) {
            MatchSlotRules.ClearOpen(slot);
            return;
        }

        if (!wasOccupied) {
            MatchSlotRules.FillNewOccupant(_host.Skirmish, i);
        }

        slot.Team = _team[i].Index <= 0 ? 0 : Math.Clamp(_team[i].Index, 1, SlotPalette.TeamCount);
        slot.Position = _pos[i].Index <= 0 ? -1 : _pos[i].Index - 1;
        slot.Faction = _faction[i].Index <= 0
            ? FactionId.None
            : CampaignLocks.PlayableEmblems[Math.Clamp(_faction[i].Index - 1, 0, CampaignLocks.PlayableEmblems.Length - 1)];
        slot.ColorIndex = _color[i].Index <= 0 ? -1 : Math.Clamp(_color[i].Index - 1, 0, SlotPalette.Count - 1);
        slot.Name = slot.Kind == MatchSlotKind.Human ? "Player" : "CPU";
    }

    private void Launch() {
        var report = MatchSlotRules.Evaluate(_host.Skirmish);
        if (!report.CanStart) {
            return;
        }

        _host.Skirmish.Kind = MatchKind.Skirmish;
        _host.Launch(_host.Skirmish);
    }

    private int VisibleSlots() {
        var n = ShownMap().PlayerSlots;
        return Math.Min(Math.Clamp(n, 2, MatchSetup.MaxSlots), Math.Max(_host.Skirmish.Slots.Count, 0));
    }

    private SkirmishMapInfo ShownMap() {
        return SkirmishMapCatalog.Find(_shownMapId, _host.Pack);
    }

    private static Rectangle MapRect() {
        return new Rectangle(1264, 160, 608, 320);
    }

    private void DrawMinimap(UiContext context, Rectangle bounds) {
        var n = VisibleSlots();
        var seats = new List<(int Position, int ColorIndex)>();
        for (var position = 0; position < n; position++) {
            var occupant = MatchSlotRules.OccupantAt(_host.Skirmish, position);
            if (occupant is not null && occupant.ColorIndex >= 0) {
                seats.Add((position + 1, occupant.ColorIndex));
            }
        }

        UiMinimap.DrawSeats(context, bounds, n, seats);
    }
}
