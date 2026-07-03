using Microsoft.Xna.Framework;
using T1InvRec.Data.Campaign;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Shared Player / Team / Pos / Faction / Color grid for skirmish and custom lobby.
/// </summary>
public sealed class MatchSlotTable {
    private readonly UiCycleField[] _kind = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _team = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _pos = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _faction = new UiCycleField[MatchSetup.MaxSlots];
    private readonly UiCycleField[] _color = new UiCycleField[MatchSetup.MaxSlots];
    private readonly MenuHost _host;
    private readonly Func<MatchSetup> _setup;
    private bool _wired;

    public MatchSlotTable(MenuHost host, Func<MatchSetup> setup, int x, int headerY, int rowY) {
        _host = host;
        _setup = setup;
        Table = new UiTableGrid(x, headerY, rowY, 44, MatchSetup.MaxSlots, 260, 80, 72, 200, 148);
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _kind[i] = new UiCycleField { WheelScope = Table };
            _team[i] = new UiCycleField { WheelScope = Table };
            _pos[i] = new UiCycleField { WheelScope = Table };
            _faction[i] = new UiCycleField { WheelScope = Table };
            _color[i] = new UiCycleField { WheelScope = Table };
        }
    }

    public UiTableGrid Table { get; }

    public void Bind() {
        var openOptions = OpenSlotOptions();
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _kind[i].Bounds = Table.Cell(i, 0);
            _team[i].Bounds = Table.Cell(i, 1);
            _pos[i].Bounds = Table.Cell(i, 2);
            _faction[i].Bounds = Table.Cell(i, 3);
            _color[i].Bounds = Table.Cell(i, 4);
            var tableChrome = new Rectangle(Table.X - 12, Table.HeaderY - 68, Table.Width + 24, 840);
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
            _color[i].OptionAvailable = idx => {
                var live = _setup();
                return idx == 0 || (slot < live.Slots.Count && MatchSlotRules.ColorFree(live, slot, idx - 1));
            };
            _pos[i].OptionAvailable = idx => {
                var live = _setup();
                return idx == 0 || (slot < live.Slots.Count && MatchSlotRules.PositionFree(live, slot, idx - 1));
            };
        }

        if (!_wired) {
            for (var i = 0; i < MatchSetup.MaxSlots; i++) {
                var slot = i;
                _kind[i].Changed += _ => ApplyAndRepair(slot);
                _team[i].Changed += _ => ApplyAndRepair(slot);
                _pos[i].Changed += _ => ApplyAndRepair(slot);
                _faction[i].Changed += _ => ApplyAndRepair(slot);
                _color[i].Changed += _ => ApplyAndRepair(slot);
            }

            _wired = true;
        }

        Refresh(_setup());
    }

    public IEnumerable<IUiFocusTarget> FocusTargets(int visible) {
        for (var i = 0; i < visible; i++) {
            for (var col = 0; col < 5; col++) {
                var cell = Cell(i, col);
                if (cell.CanFocus) {
                    yield return cell;
                }
            }
        }
    }

    public void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput, int visible) {
        var setup = _setup();
        RefreshPosOptions(visible);
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            var on = i < visible && i < setup.Slots.Count;
            _kind[i].Visible = on;
            _team[i].Visible = on;
            _pos[i].Visible = on;
            _faction[i].Visible = on;
            _color[i].Visible = on;
            if (!on) {
                continue;
            }

            var occupied = MatchSlotRules.Occupied(setup.Slots[i]);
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
            SyncRowFromSlot(setup, i);
        }

        for (var i = 0; i < visible; i++) {
            _kind[i].Update(context, input, previousInput);
            _team[i].Update(context, input, previousInput);
            _pos[i].Update(context, input, previousInput);
            _faction[i].Update(context, input, previousInput);
            _color[i].Update(context, input, previousInput);
            if (input.DoubleClick && Table.Row(i).Contains(input.DesignPosition)) {
                for (var col = 0; col < 5; col++) {
                    if (Cell(i, col).Bounds.Contains(input.DesignPosition) && !Cell(i, col).Disabled) {
                        Cell(i, col).OpenList();
                    }
                }
            }
        }
    }

    public void Draw(UiContext context, int visible) {
        var setup = _setup();
        Table.SetVisibleRows(visible);
        var tableH = Math.Max(160, Table.RowY - Table.HeaderY + visible * Table.RowHeight + 20);
        var tablePanel = new Rectangle(Table.X - 12, Table.HeaderY - 68, Table.Width + 24, tableH + 68);
        UiDraw.Panel(context, tablePanel, UiTheme.PanelSolid, UiTheme.Border);
        DrawHeader(context, 0, "ui.skirmish.player");
        DrawHeader(context, 1, "ui.skirmish.team");
        DrawHeader(context, 2, "ui.skirmish.pos");
        DrawHeader(context, 3, "ui.skirmish.faction");
        DrawHeader(context, 4, "ui.skirmish.color");
        Table.Draw(context);
        for (var i = 0; i < visible; i++) {
            var occupied = i < setup.Slots.Count && MatchSlotRules.Occupied(setup.Slots[i]);
            if (!occupied) {
                UiDraw.Fill(context, Table.Row(i), new Color(10, 14, 22, 230));
            }

            var cellFocused = false;
            for (var col = 0; col < 5; col++) {
                if (Cell(i, col).Focused) {
                    cellFocused = true;
                    break;
                }
            }

            if (cellFocused) {
                UiDraw.Border(context, Table.Row(i), UiTheme.CyanSoft);
            }

            _kind[i].Draw(context);
            _team[i].Draw(context);
            _pos[i].Draw(context);
            _faction[i].Draw(context);
            _color[i].Draw(context);
        }
    }

    private void Refresh(MatchSetup setup) {
        RefreshPosOptions(Math.Min(setup.Slots.Count, MatchSetup.MaxSlots));
        for (var i = 0; i < setup.Slots.Count && i < MatchSetup.MaxSlots; i++) {
            SyncRowFromSlot(setup, i);
        }
    }

    private void ApplyAndRepair(int i) {
        var setup = _setup();
        if (i < 0 || i >= setup.Slots.Count) {
            return;
        }

        ApplyRow(setup, i);
        MatchSlotRules.Repair(setup);
        Refresh(setup);
    }

    private void ApplyRow(MatchSetup setup, int i) {
        var slot = setup.Slots[i];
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
            MatchSlotRules.FillNewOccupant(setup, i);
        }

        slot.Team = _team[i].Index <= 0 ? 0 : Math.Clamp(_team[i].Index, 1, SlotPalette.TeamCount);
        slot.Position = _pos[i].Index <= 0 ? -1 : _pos[i].Index - 1;
        slot.Faction = _faction[i].Index <= 0
            ? FactionId.None
            : CampaignLocks.PlayableEmblems[Math.Clamp(_faction[i].Index - 1, 0, CampaignLocks.PlayableEmblems.Length - 1)];
        slot.ColorIndex = _color[i].Index <= 0 ? -1 : Math.Clamp(_color[i].Index - 1, 0, SlotPalette.Count - 1);
        if (slot.Kind == MatchSlotKind.Human) {
            if (string.IsNullOrWhiteSpace(slot.Name)) {
                slot.Name = "Player";
            }
        } else {
            slot.Name = "CPU";
        }
    }

    private void SyncRowFromSlot(MatchSetup setup, int i) {
        if (i < 0 || i >= setup.Slots.Count) {
            return;
        }

        var slot = setup.Slots[i];
        _kind[i].Index = i == 0 ? 0 : AiDifficultyCatalog.PlayerColumnIndex(slot);
        _team[i].Index = slot.Team >= 1 ? slot.Team : 0;
        _pos[i].Index = slot.Position >= 0 ? slot.Position + 1 : 0;
        var factionIndex = Array.IndexOf(CampaignLocks.PlayableEmblems, slot.Faction);
        _faction[i].Index = factionIndex >= 0 ? factionIndex + 1 : 0;
        _color[i].Index = slot.ColorIndex >= 0 ? slot.ColorIndex + 1 : 0;
    }

    private void RefreshPosOptions(int visible) {
        var n = Math.Max(2, visible);
        var labels = UnassignedThen(Enumerable.Range(1, n).Select(v => v.ToString()));
        for (var i = 0; i < MatchSetup.MaxSlots; i++) {
            _pos[i].Options = labels;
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
        UiDraw.TextCentered(context, _host.T(key), Table.Header(col), UiTheme.TextAmber, UiType.Caption);
    }

    private static List<string> UnassignedThen(IEnumerable<string> rest) {
        var options = new List<string> { MatchSlotRules.UnassignedLabel };
        options.AddRange(rest);
        return options;
    }
}
