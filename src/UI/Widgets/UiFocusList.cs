using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Keyboard/mouse focus. Arrows jump to the nearest interactable in that direction; Tab walks the list.
/// </summary>
public sealed class UiFocusList {
    private readonly List<IUiFocusTarget> _items = [];

    public int Index { get; private set; }
    public bool ArrowNav { get; set; } = true;

    public IUiFocusTarget? Current => Index >= 0 && Index < _items.Count ? _items[Index] : null;

    public string Hint => Current is UiButton button ? button.Hint : "";

    public void Set(params IUiFocusTarget[] items) {
        Set((IEnumerable<IUiFocusTarget>)items);
    }

    public void Set(MenuHost host, params IUiFocusTarget[] items) {
        Set(AppendGlobe(host, items));
    }

    public void Set(IEnumerable<IUiFocusTarget> items) {
        var current = Current;
        foreach (var item in _items) {
            item.Focused = false;
        }

        _items.Clear();
        foreach (var item in items) {
            if (item.CanFocus && item.FocusBounds.Width > 0 && item.FocusBounds.Height > 0) {
                _items.Add(item);
            }
        }

        var kept = current is null ? -1 : _items.IndexOf(current);
        Index = kept >= 0 ? kept : UiSpatialNav.First(_items) ?? 0;
        Apply();
    }

    public void Focus(IUiFocusTarget? item) {
        var index = item is null ? -1 : _items.IndexOf(item);
        if (index >= 0) {
            Index = index;
            Apply();
        }
    }

    public void Update(UiInputSnapshot input, UiInputSnapshot previous) {
        if (_items.Count == 0) {
            return;
        }

        if (input.DesignPosition != previous.DesignPosition || input.PrimaryPressed(previous)) {
            var hover = UiSpatialNav.AtPoint(_items, input.DesignPosition);
            if (hover is int hoverIndex) {
                Index = hoverIndex;
            }
        }

        var current = Current;
        var typing = current is { CaptureTextEdit: true, CanFocus: true };
        var holdHorizontal = typing || current is { CaptureHorizontalArrows: true, CanFocus: true };
        if (ArrowNav) {
            if (input.RightPressed(previous) && !holdHorizontal) {
                Move(UiNavDir.Right);
            } else if (input.LeftPressed(previous) && !holdHorizontal) {
                Move(UiNavDir.Left);
            } else if (input.DownPressed(previous) && !typing) {
                Move(UiNavDir.Down);
            } else if (input.UpPressed(previous) && !typing) {
                Move(UiNavDir.Up);
            }
        }

        if (input.TabPressed(previous)) {
            Step(1);
        } else if (input.FocusPrevPressed(previous)) {
            Step(-1);
        } else if (!typing && input.HomePressed(previous)) {
            Index = UiSpatialNav.First(_items) ?? Index;
        } else if (!typing && input.EndPressed(previous)) {
            for (var i = _items.Count - 1; i >= 0; i--) {
                if (_items[i].CanFocus) {
                    Index = i;
                    break;
                }
            }
        }

        if (Current is UiHotspot spot && spot.CanFocus &&
            (input.ConfirmPressed(previous) || (input.PrimaryPressed(previous) && spot.FocusBounds.Contains(input.DesignPosition)))) {
            spot.Confirm();
        }

        Apply();
    }

    private void Move(UiNavDir dir) {
        if (!Current?.CanFocus ?? true) {
            Index = UiSpatialNav.First(_items) ?? Index;
            return;
        }

        var next = UiSpatialNav.Nearest(_items, Index, dir);
        if (next is int index) {
            Index = index;
        }
    }

    private void Step(int delta) {
        if (_items.Count == 0) {
            return;
        }

        for (var n = 0; n < _items.Count; n++) {
            Index = (Index + delta + _items.Count) % _items.Count;
            if (_items[Index].CanFocus) {
                return;
            }
        }
    }

    private void Apply() {
        for (var i = 0; i < _items.Count; i++) {
            _items[i].Focused = i == Index && _items[i].CanFocus;
        }
    }

    private static IEnumerable<IUiFocusTarget> AppendGlobe(MenuHost host, IEnumerable<IUiFocusTarget> items) {
        foreach (var item in items) {
            yield return item;
        }

        yield return host.Globe;
    }
}
