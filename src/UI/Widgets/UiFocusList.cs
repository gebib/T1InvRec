using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Keyboard/mouse focus. Arrows and mouse-wheel notches jump to the nearest interactable
///     in that direction; Tab walks the list.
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

        if (UiNav.PointerSelects(input, previous)) {
            var hover = UiSpatialNav.AtPoint(_items, input.DesignPosition);
            if (hover is int hoverIndex) {
                Index = hoverIndex;
            }
        }

        var current = Current;
        var typing = current is { CaptureTextEdit: true, CanFocus: true };
        var holdHorizontal = typing || current is { CaptureHorizontalArrows: true, CanFocus: true };
        var holdVertical = typing || current is { CaptureVerticalArrows: true, CanFocus: true };
        if (ArrowNav) {
            if (!holdHorizontal) {
                ApplyArrows(input, previous, horizontal: true, _items);
            }

            if (!holdVertical && !typing) {
                ApplyArrows(input, previous, horizontal: false, _items);
            }

            if (!typing) {
                ApplyPointerWheel(input, previous, holdHorizontal, holdVertical);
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
            (input.ActivatePressed(previous) || (input.PrimaryPressed(previous) && input.PointerOver(spot.FocusBounds)))) {
            spot.Confirm();
        }

        Apply();
    }

    private void ApplyPointerWheel(UiInputSnapshot input, UiInputSnapshot previous, bool holdHorizontal, bool holdVertical) {
        if (UiNav.Notches(input.WheelDelta) == 0 && UiNav.Notches(input.HorizontalWheelDelta) == 0) {
            return;
        }

        var hover = UiSpatialNav.AtPoint(_items, input.DesignPosition);
        if (hover is int hoverIndex) {
            if (_items[hoverIndex].CapturePointerWheel) {
                if (!UiNav.KeySelects(input, previous)) {
                    Index = hoverIndex;
                }

                return;
            }

            if (_items[hoverIndex].CaptureVerticalArrows) {
                return;
            }
        }

        var scope = hover is int hi ? _items[hi].WheelScope : null;
        if (scope is null) {
            if (!holdHorizontal) {
                ApplyWheel(input, horizontal: true, _items);
            }

            if (!holdVertical) {
                ApplyWheel(input, horizontal: false, _items);
            }

            return;
        }

        var group = new List<IUiFocusTarget>();
        foreach (var item in _items) {
            if (ReferenceEquals(item.WheelScope, scope) && item.CanFocus) {
                group.Add(item);
            }
        }

        if (group.Count <= 1) {
            return;
        }

        if (hover is int inside && !ReferenceEquals(Current?.WheelScope, scope) && !UiNav.KeySelects(input, previous)) {
            Index = inside;
        }

        ApplyWheel(input, horizontal: true, group);
        ApplyWheel(input, horizontal: false, group);
    }

    private void ApplyArrows(UiInputSnapshot input, UiInputSnapshot previous, bool horizontal, IReadOnlyList<IUiFocusTarget> items) {
        var steps = 0;
        if (horizontal) {
            if (input.RightPressed(previous)) {
                steps++;
            }

            if (input.LeftPressed(previous)) {
                steps--;
            }
        } else if (input.DownPressed(previous)) {
            steps++;
        } else if (input.UpPressed(previous)) {
            steps--;
        }

        StepDir(steps, horizontal, items);
    }

    private void ApplyWheel(UiInputSnapshot input, bool horizontal, IReadOnlyList<IUiFocusTarget> items) {
        var steps = horizontal
            ? UiNav.Notches(input.HorizontalWheelDelta)
            : -UiNav.Notches(input.WheelDelta);
        StepDir(steps, horizontal, items);
    }

    private void StepDir(int steps, bool horizontal, IReadOnlyList<IUiFocusTarget> items) {
        if (steps == 0 || items.Count == 0) {
            return;
        }

        var dir = steps > 0
            ? horizontal ? UiNavDir.Right : UiNavDir.Down
            : horizontal ? UiNavDir.Left : UiNavDir.Up;
        for (var n = 0; n < Math.Abs(steps); n++) {
            Move(dir, items);
        }
    }

    private void Move(UiNavDir dir) {
        Move(dir, _items);
    }

    private void Move(UiNavDir dir, IReadOnlyList<IUiFocusTarget> items) {
        var current = items is List<IUiFocusTarget> list
            ? list.IndexOf(Current!)
            : IndexIn(items, Current);
        if (current < 0 || !(items[current].CanFocus)) {
            var first = UiSpatialNav.First(items);
            if (first is int index) {
                Focus(items[index]);
            }

            return;
        }

        var next = UiSpatialNav.NearestOrWrap(items, current, dir);
        if (next is int found) {
            Focus(items[found]);
        }
    }

    private static int IndexIn(IReadOnlyList<IUiFocusTarget> items, IUiFocusTarget? item) {
        if (item is null) {
            return -1;
        }

        for (var i = 0; i < items.Count; i++) {
            if (ReferenceEquals(items[i], item)) {
                return i;
            }
        }

        return -1;
    }

    private void Step(int delta) {
        if (_items.Count == 0) {
            return;
        }

        if (Index < 0 || Index >= _items.Count) {
            Index = delta > 0 ? -1 : 0;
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
