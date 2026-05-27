using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Centered dialog on a dimmed page. One instance lives on the menu host.
///     Arrow keys use the same spatial focus as the rest of the menus.
/// </summary>
public sealed class UiModal {
    private const int RowHeight = 44;
    private readonly List<(string Label, Action Act, bool Danger)> _actions = [];
    private readonly UiButton[] _buttons = [new(), new(), new()];
    private readonly List<UiHotspot> _listSpots = [];
    private readonly UiFocusList _focus = new();
    private readonly UiScrollBar _scrollBar = new();
    private Action<int>? _onOk;
    private Action? _onCancel;
    private int _scroll;
    private bool _seedFocus;

    public bool Visible { get; private set; }
    public string Title { get; private set; } = "";
    public string Body { get; private set; } = "";
    public IReadOnlyList<string>? List { get; private set; }
    public int ListIndex { get; private set; }
    public int Width { get; set; } = 760;
    public int Height { get; set; } = 420;

    public UiModal() {
        for (var i = 0; i < _buttons.Length; i++) {
            var index = i;
            _buttons[i].UseAtlas = false;
            _buttons[i].Clicked += () => {
                if (Visible && index < _actions.Count) {
                    _actions[index].Act.Invoke();
                }
            };
        }
    }

    public Rectangle Panel {
        get {
            var x = (UiContext.DesignWidth - Width) / 2;
            var y = (UiContext.DesignHeight - Height) / 2;
            return new Rectangle(x, y, Width, Height);
        }
    }

    public void Show(string title, string body, params (string Label, Action Act)[] buttons) {
        Title = title;
        Body = body;
        List = null;
        _onOk = null;
        _onCancel = null;
        _actions.Clear();
        foreach (var (label, act) in buttons) {
            _actions.Add((label, act, false));
        }

        _scroll = 0;
        _seedFocus = true;
        Visible = true;
        UiCycleField.CloseOpen();
    }

    public void ShowList(
        string title,
        IReadOnlyList<string> items,
        int selected,
        Action<int> onOk,
        Action? onCancel = null,
        string okLabel = "OK",
        string cancelLabel = "Cancel") {
        Title = title;
        Body = "";
        List = items;
        ListIndex = Math.Clamp(selected, 0, Math.Max(0, items.Count - 1));
        _onOk = onOk;
        _onCancel = onCancel;
        _actions.Clear();
        _actions.Add((okLabel, () => {
            _onOk?.Invoke(ListIndex);
            Hide();
        }, false));
        _actions.Add((cancelLabel, () => {
            _onCancel?.Invoke();
            Hide();
        }, false));
        Width = 720;
        Height = 720;
        Visible = true;
        UiCycleField.CloseOpen();
        EnsureSpots(items.Count);
        EnsureVisible();
        _seedFocus = true;
    }

    public void Hide() {
        Visible = false;
        List = null;
        _onOk = null;
        _onCancel = null;
        _actions.Clear();
        _scroll = 0;
        ListIndex = 0;
        _focus.Set();
    }

    public void Cancel() {
        _onCancel?.Invoke();
        Hide();
    }

    private void AcceptList() {
        _onOk?.Invoke(ListIndex);
        Hide();
    }

    public void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (!Visible) {
            return;
        }

        LayoutButtons(context);
        var list = List;
        var targets = new List<IUiFocusTarget>();
        if (list is { Count: > 0 }) {
            _scrollBar.Track = ScrollTrack();
            _scroll = _scrollBar.Update(_scroll, VisibleRows(), list.Count, input, previous);
            EnsureSpots(list.Count);
            for (var i = 0; i < list.Count; i++) {
                _listSpots[i].Bounds = ListRow(i);
                _listSpots[i].Visible = true;
                targets.Add(_listSpots[i]);
            }

            if (!_scrollBar.Busy && input.DoubleClick) {
                for (var i = 0; i < list.Count; i++) {
                    if (!ListRow(i).Contains(input.DesignPosition)) {
                        continue;
                    }

                    ListIndex = i;
                    AcceptList();
                    return;
                }
            }
        }

        var count = VisibleButtonCount();
        for (var i = 0; i < count; i++) {
            if (_buttons[i].CanFocus) {
                targets.Add(_buttons[i]);
            }
        }

        _focus.Set(targets);
        if (_seedFocus) {
            _seedFocus = false;
            if (list is { Count: > 0 } && ListIndex < _listSpots.Count) {
                _focus.Focus(_listSpots[ListIndex]);
                _focus.EnterScope(this);
            }
        }

        _focus.Update(input, previous, context);
        if (!Visible) {
            return;
        }

        for (var i = 0; i < _listSpots.Count; i++) {
            if (_listSpots[i].Focused) {
                ListIndex = i;
                EnsureVisible();
                break;
            }
        }

        for (var i = 0; i < _buttons.Length; i++) {
            _buttons[i].Update(context, input, previous);
            if (!Visible) {
                return;
            }
        }
    }

    public void Draw(UiContext context) {
        if (!Visible) {
            return;
        }

        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), UiTheme.Overlay);
        var panel = Panel;
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Orange);
        UiDraw.TextCentered(context, Title, new Rectangle(panel.X, panel.Y + 20, panel.Width, 40), UiTheme.Orange, UiType.Title);
        if (!string.IsNullOrWhiteSpace(Body)) {
            UiDraw.TextCentered(context, Body, new Rectangle(panel.X + 32, panel.Y + 80, panel.Width - 64, 180), UiTheme.Text, UiType.Body);
        }

        if (List is not null) {
            var last = Math.Min(List.Count, _scroll + VisibleRows());
            for (var i = _scroll; i < last; i++) {
                var row = ListRow(i);
                var hover = context.PointerLive && row.Contains(context.Pointer);
                var on = i == ListIndex || (i < _listSpots.Count && _listSpots[i].Focused);
                UiDraw.Fill(context, row, UiTheme.BgRaised);
                if (on) {
                    UiDraw.OrangeEdge(context, row);
                } else if (hover) {
                    UiDraw.Border(context, row, UiTheme.Cyan);
                } else {
                    UiDraw.Border(context, row, UiTheme.Border);
                }

                UiDraw.Text(context, List[i], new Vector2(row.X + 16, row.Y + 10), on ? UiTheme.CyanSoft : UiTheme.Text, UiType.Body);
            }

            _scrollBar.Track = ScrollTrack();
            _scrollBar.Draw(context, _scroll, VisibleRows(), List.Count);
        }

        var count = VisibleButtonCount();
        for (var i = 0; i < count; i++) {
            _buttons[i].Draw(context);
        }
    }

    private void LayoutButtons(UiContext context) {
        var panel = Panel;
        var count = VisibleButtonCount();
        var gap = 24;
        var widths = new int[count];
        for (var i = 0; i < count; i++) {
            _buttons[i].Text = _actions[i].Label;
            var text = (int)MathF.Ceiling(UiDraw.Measure(context, _buttons[i].Text, UiType.Label).X);
            widths[i] = UiFit.ContentWidth(160, text, UiFit.MenuPadX);
        }

        var total = 0;
        for (var i = 0; i < count; i++) {
            total += widths[i];
            if (i + 1 < count) {
                total += gap;
            }
        }

        var startX = panel.X + (panel.Width - total) / 2;
        for (var i = 0; i < _buttons.Length; i++) {
            if (i >= count) {
                _buttons[i].Visible = false;
                _buttons[i].Focused = false;
                continue;
            }

            _buttons[i].Visible = true;
            _buttons[i].Text = _actions[i].Label;
            _buttons[i].Bounds = new Rectangle(startX, panel.Bottom - 72, widths[i], 48);
            startX += widths[i] + gap;
        }
    }

    private int VisibleButtonCount() {
        return Math.Min(_actions.Count, _buttons.Length);
    }

    private void EnsureSpots(int count) {
        while (_listSpots.Count < count) {
            var index = _listSpots.Count;
            var spot = new UiHotspot { WheelScope = this };
            spot.Clicked += () => {
                if (!Visible || List is null || index >= List.Count) {
                    return;
                }

                ListIndex = index;
                EnsureVisible();
            };
            _listSpots.Add(spot);
        }
    }

    private Rectangle ListArea() {
        var panel = Panel;
        return new Rectangle(panel.X + 40, panel.Y + 80, panel.Width - 96, panel.Height - 80 - 88);
    }

    private Rectangle ScrollTrack() {
        var area = ListArea();
        return new Rectangle(area.Right + 4, area.Y, UiDraw.ScrollWidth, area.Height);
    }

    private int VisibleRows() {
        return Math.Max(1, ListArea().Height / RowHeight);
    }

    private int MaxScroll() {
        if (List is null) {
            return 0;
        }

        return Math.Max(0, List.Count - VisibleRows());
    }

    private void EnsureVisible() {
        var vis = VisibleRows();
        if (ListIndex < _scroll) {
            _scroll = ListIndex;
        } else if (ListIndex >= _scroll + vis) {
            _scroll = ListIndex - vis + 1;
        }

        _scroll = Math.Clamp(_scroll, 0, MaxScroll());
    }

    private Rectangle ListRow(int index) {
        var area = ListArea();
        return new Rectangle(area.X, area.Y + (index - _scroll) * RowHeight, area.Width, RowHeight - 4);
    }
}
