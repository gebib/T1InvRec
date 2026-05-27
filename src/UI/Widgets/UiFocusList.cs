using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Social;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Keyboard/mouse focus. Tab and arrows walk top-level components only. Tables/lists are one
///     stop until Enter opens them; Tab always leaves an open table, dropdown, or text field.
/// </summary>
public sealed class UiFocusList {
    private readonly List<IUiFocusTarget> _items = [];
    private MenuHost? _host;
    private object? _enteredScope;
    private bool _keyOnGroup;
    private IUiFocusTarget? _tracedHover;

    public static bool ScopeArmedThisFrame { get; private set; }

    public static bool ActivatedThisFrame { get; private set; }

    public static UiFocusList? Active { get; private set; }

    public static bool TryLeaveActive() {
        return Active?.TryLeaveScope() == true;
    }

    public int Index { get; private set; }
    public bool ArrowNav { get; set; } = true;
    public bool LeaveText { get; set; }

    public IUiFocusTarget? Current => Index >= 0 && Index < _items.Count ? _items[Index] : null;

    public Rectangle ComponentChrome { get; private set; }

    public bool Entered(object? scope) {
        return scope is not null && ReferenceEquals(_enteredScope, scope);
    }

    public bool TryLeaveScope() {
        var left = false;
        if (UiCycleField.Open is not null) {
            UiCycleField.CloseOpen();
            left = true;
        }

        if (Current is UiTextField field && field.Editing) {
            field.EndEdit();
            left = true;
        }

        if (_enteredScope is not null) {
            _enteredScope = null;
            if (Current is { } current && IsNavGroup(current) && current.WheelScope is { } scope) {
                var first = FirstInScope(scope);
                if (first >= 0) {
                    Index = first;
                }

                _keyOnGroup = true;
            }

            left = true;
        }

        if (left) {
            Apply();
        }

        return left;
    }

    public void EnterScope(object? scope) {
        if (scope is not null) {
            _enteredScope = scope;
        }
    }

    public string Hint => Current is UiButton button ? button.Hint : "";

    public void Set(params IUiFocusTarget[] items) {
        Set((IEnumerable<IUiFocusTarget>)items);
    }

    public void Set(MenuHost host, params IUiFocusTarget[] items) {
        _host = host;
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
        if (kept < 0 && current?.WheelScope is { } scope) {
            kept = FirstInScope(scope);
        }

        if (kept < 0 && _enteredScope is { } entered) {
            kept = FirstInScope(entered);
        }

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

    public void Update(UiInputSnapshot input, UiInputSnapshot previous, UiContext? ui = null) {
        Active = this;
        ScopeArmedThisFrame = false;
        ActivatedThisFrame = false;
        if (_items.Count == 0) {
            return;
        }

        if (UiNav.PointerSelects(input, previous)) {
            var hover = UiSpatialNav.AtPoint(_items, input.DesignPosition);
            if (hover is int hoverIndex) {
                Index = hoverIndex;
                _keyOnGroup = false;
            }
        }

        if (_enteredScope is not null && input.PrimaryPressed(previous) && !PointerInScope(input.DesignPosition, _enteredScope)) {
            _enteredScope = null;
        }

        if (Current is { } live && _enteredScope is not null && !ReferenceEquals(live.WheelScope, _enteredScope)) {
            _enteredScope = null;
        }

        if (LeaveText || _host?.ConsumeLeaveText() == true) {
            LeaveText = false;
            LeaveTextField();
        }

        var current = Current;
        var typing = current is { CaptureTextEdit: true, CanFocus: true };
        var holdHorizontal = typing || current is { CaptureHorizontalArrows: true, CanFocus: true };
        var holdVertical = current is { CaptureVerticalArrows: true, CanFocus: true };
        if (ArrowNav) {
            if (!holdHorizontal) {
                ApplyArrows(input, previous, horizontal: true);
            }

            if (!holdVertical) {
                ApplyArrows(input, previous, horizontal: false);
            }

            if (!typing) {
                ApplyPointerWheel(input, previous, holdHorizontal, holdVertical);
            }

            if (holdHorizontal || holdVertical || input.UpPressed(previous) || input.DownPressed(previous)
                || input.LeftPressed(previous) || input.RightPressed(previous)) {
                MarkKeyOnGroup();
            }
        }

        if (input.TabPressed(previous)) {
            LeaveActive();
            StepComponent(1);
            MarkKeyOnGroup();
        } else if (input.FocusPrevPressed(previous)) {
            LeaveActive();
            StepComponent(-1);
            MarkKeyOnGroup();
        } else if (!typing && input.HomePressed(previous)) {
            JumpComponent(first: true);
            MarkKeyOnGroup();
        } else if (!typing && input.EndPressed(previous)) {
            JumpComponent(first: false);
            MarkKeyOnGroup();
        }

        if (Current is { } armed && input.ActivatePressed(previous) && IsNavGroup(armed) && !Entered(armed.WheelScope)) {
            _enteredScope = armed.WheelScope;
            ScopeArmedThisFrame = true;
            var first = FirstInScope(armed.WheelScope);
            if (first >= 0) {
                Index = first;
            }
        } else if (Current is UiHotspot spot && spot.CanFocus &&
                   (input.ActivatePressed(previous) || (input.PrimaryPressed(previous) && input.PointerOver(spot.FocusBounds)))) {
            spot.Confirm();
            ActivatedThisFrame = true;
            if (IsNavGroup(spot)) {
                _enteredScope = null;
            }
        } else if (Current is SocialNick nick && nick.CanFocus &&
                   (input.ActivatePressed(previous) || (input.PrimaryPressed(previous) && input.PointerOver(nick.FocusBounds)))) {
            nick.Confirm();
            ActivatedThisFrame = true;
        }

        Apply();
        TracePointer(input, previous, ui);
    }

    private void TracePointer(UiInputSnapshot input, UiInputSnapshot previous, UiContext? ui) {
        var screen = _host?.Screens.ActiveScreen?.GetType().Name;
        var hoverIndex = input.PointerLive ? UiSpatialNav.AtPoint(_items, input.DesignPosition) : null;
        var hovered = hoverIndex is int at ? _items[at] : null;
        if (!ReferenceEquals(hovered, _tracedHover)) {
            _tracedHover = hovered;
            if (hovered is not null) {
                UiNavTrace.Hover(screen, hovered, Entered(hovered.WheelScope), hoverIndex ?? Index);
            }
        }

        if (ui is not null && hovered is not null) {
            ui.PlayHoverSfx(hovered);
        }

        if (hovered is null) {
            return;
        }

        var entered = Entered(hovered.WheelScope);
        var keyOnGroup = IsNavGroup(hovered) && !entered;
        if (input.PrimaryPressed(previous)) {
            UiNavTrace.Interact("click", screen, hovered, entered, keyOnGroup, hoverIndex ?? Index);
        }

        if (input.SecondaryPressed(previous)) {
            UiNavTrace.Interact("right-click", screen, hovered, entered, keyOnGroup, hoverIndex ?? Index);
        }

        if (input.ActivatePressed(previous)) {
            UiNavTrace.Interact("activate", screen, Current ?? hovered, entered, keyOnGroup, Index);
        }

        if (UiNav.Notches(input.WheelDelta) != 0 || UiNav.Notches(input.HorizontalWheelDelta) != 0) {
            UiNavTrace.Interact("wheel", screen, hovered, entered, keyOnGroup, hoverIndex ?? Index);
        }
    }

    private void LeaveActive() {
        _enteredScope = null;
        if (Current is UiTextField field && field.Editing) {
            field.EndEdit();
        }
    }

    private void LeaveTextField() {
        if (Current is UiTextField field && field.Editing) {
            field.EndEdit();
            return;
        }

        var from = Current;
        Move(UiNavDir.Down);
        if (ReferenceEquals(Current, from)) {
            StepComponent(1);
        }
    }

    private void ApplyPointerWheel(UiInputSnapshot input, UiInputSnapshot previous, bool holdHorizontal, bool holdVertical) {
        if (UiNav.Notches(input.WheelDelta) == 0 && UiNav.Notches(input.HorizontalWheelDelta) == 0) {
            return;
        }

        var hover = UiSpatialNav.AtPoint(_items, input.DesignPosition);
        if (hover is int hoverIndex) {
            if (IsNavGroup(_items[hoverIndex]) && !Entered(_items[hoverIndex].WheelScope)) {
                if (!UiNav.KeySelects(input, previous)) {
                    Index = hoverIndex;
                    _keyOnGroup = false;
                }

                return;
            }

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
            var skip = Current is not null && IsNavGroup(Current) && !Entered(Current.WheelScope)
                ? Current.WheelScope
                : null;
            if (!holdHorizontal) {
                ApplyWheel(input, horizontal: true, _items, skip);
            }

            if (!holdVertical) {
                ApplyWheel(input, horizontal: false, _items, skip);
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

    private void ApplyArrows(UiInputSnapshot input, UiInputSnapshot previous, bool horizontal) {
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

        if (steps == 0) {
            return;
        }

        var current = Current;
        if (current is not null && IsNavGroup(current) && Entered(current.WheelScope)) {
            var group = Group(current.WheelScope);
            var before = Current;
            StepDir(steps, horizontal, group, skipScope: null, wrap: false);
            if (ReferenceEquals(Current, before)) {
                _enteredScope = null;
                StepDir(steps, horizontal, _items, skipScope: current.WheelScope, wrap: true);
            }

            return;
        }

        var skip = current is not null && IsNavGroup(current) ? current.WheelScope : null;
        StepDir(steps, horizontal, _items, skip, wrap: true);
    }

    private void ApplyWheel(UiInputSnapshot input, bool horizontal, IReadOnlyList<IUiFocusTarget> items, object? skipScope = null) {
        var steps = horizontal
            ? UiNav.Notches(input.HorizontalWheelDelta)
            : -UiNav.Notches(input.WheelDelta);
        StepDir(steps, horizontal, items, skipScope, wrap: true);
    }

    private void StepDir(int steps, bool horizontal, IReadOnlyList<IUiFocusTarget> items, object? skipScope, bool wrap) {
        if (steps == 0 || items.Count == 0) {
            return;
        }

        var dir = steps > 0
            ? horizontal ? UiNavDir.Right : UiNavDir.Down
            : horizontal ? UiNavDir.Left : UiNavDir.Up;
        for (var n = 0; n < Math.Abs(steps); n++) {
            Move(dir, items, skipScope, wrap);
        }
    }

    private void Move(UiNavDir dir) {
        var skip = Current is not null && IsNavGroup(Current) && !Entered(Current.WheelScope)
            ? Current.WheelScope
            : null;
        Move(dir, _items, skip, wrap: true);
    }

    private void Move(UiNavDir dir, IReadOnlyList<IUiFocusTarget> items, object? skipScope, bool wrap) {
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

        var next = wrap
            ? UiSpatialNav.NearestOrWrap(items, current, dir, skipScope)
            : UiSpatialNav.Nearest(items, current, dir, skipScope);
        if (next is int found) {
            Focus(items[found]);
        }
    }

    private List<IUiFocusTarget> Group(object? scope) {
        var group = new List<IUiFocusTarget>();
        if (scope is null) {
            return group;
        }

        foreach (var item in _items) {
            if (item.CanFocus && ReferenceEquals(item.WheelScope, scope)) {
                group.Add(item);
            }
        }

        return group;
    }

    private bool IsNavGroup(IUiFocusTarget item) {
        if (item.WheelScope is null) {
            return false;
        }

        var n = 0;
        foreach (var other in _items) {
            if (other.CanFocus && ReferenceEquals(other.WheelScope, item.WheelScope)) {
                n++;
            }
        }

        return item.CapturePointerWheel ? n > 1 : n > 0;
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

    private void StepComponent(int delta) {
        var roots = ComponentRoots();
        if (roots.Count == 0) {
            return;
        }

        var at = RootIndex(roots);
        if (at < 0) {
            at = delta > 0 ? -1 : 0;
        }

        at = (at + delta + roots.Count) % roots.Count;
        Index = roots[at];
    }

    private void JumpComponent(bool first) {
        var roots = ComponentRoots();
        if (roots.Count == 0) {
            return;
        }

        Index = first ? roots[0] : roots[^1];
    }

    private List<int> ComponentRoots() {
        var roots = new List<int>();
        var seen = new HashSet<object>();
        for (var i = 0; i < _items.Count; i++) {
            if (!_items[i].CanFocus) {
                continue;
            }

            if (IsNavGroup(_items[i]) && _items[i].WheelScope is { } scope) {
                if (seen.Add(scope)) {
                    roots.Add(FirstInScope(scope));
                }

                continue;
            }

            roots.Add(i);
        }

        return roots;
    }

    private int RootIndex(List<int> roots) {
        if (Current is { } current && IsNavGroup(current) && current.WheelScope is { } scope) {
            var head = FirstInScope(scope);
            return roots.IndexOf(head);
        }

        return roots.IndexOf(Index);
    }

    private int FirstInScope(object? scope) {
        if (scope is null) {
            return -1;
        }

        for (var i = 0; i < _items.Count; i++) {
            if (_items[i].CanFocus && ReferenceEquals(_items[i].WheelScope, scope)) {
                return i;
            }
        }

        return -1;
    }

    private bool PointerInScope(Point point, object? scope) {
        if (scope is null) {
            return false;
        }

        foreach (var item in _items) {
            if (!item.CanFocus || !ReferenceEquals(item.WheelScope, scope)) {
                continue;
            }

            if (item.FocusBounds.Contains(point) || (item.GroupBounds.Width > 0 && item.GroupBounds.Contains(point))) {
                return true;
            }
        }

        return false;
    }

    private void Apply() {
        var idleGroup = Current is { } cur && IsNavGroup(cur) && !Entered(cur.WheelScope);
        var hideRows = idleGroup && _keyOnGroup && HasExplicitGroupChrome(Current!.WheelScope);
        ComponentChrome = default;
        for (var i = 0; i < _items.Count; i++) {
            var hideRow = hideRows && ReferenceEquals(_items[i].WheelScope, Current!.WheelScope);
            _items[i].Focused = i == Index && _items[i].CanFocus && !hideRow;
        }

        if (hideRows && Current is { } group) {
            ComponentChrome = ResolveGroupBounds(group.WheelScope);
        }

        var entered = Current is { } live && Entered(live.WheelScope);
        UiNavTrace.Selected(
            _host?.Screens.ActiveScreen?.GetType().Name,
            Current,
            entered,
            _keyOnGroup,
            Index);
    }

    private void MarkKeyOnGroup() {
        _keyOnGroup = Current is { } current && IsNavGroup(current) && !Entered(current.WheelScope);
    }

    private bool HasExplicitGroupChrome(object? scope) {
        foreach (var item in Group(scope)) {
            if (item.GroupBounds.Width > 0 && item.GroupBounds.Height > 0) {
                return true;
            }
        }

        return false;
    }

    private Rectangle ResolveGroupBounds(object? scope) {
        var bounds = Rectangle.Empty;
        foreach (var item in Group(scope)) {
            var extra = item.GroupBounds;
            var piece = extra.Width > 0 ? extra : item.FocusBounds;
            bounds = bounds.IsEmpty ? piece : Rectangle.Union(bounds, piece);
        }

        return bounds;
    }

    public void DrawComponentChrome(UiContext context) {
        if (ComponentChrome.Width > 0 && ComponentChrome.Height > 0) {
            UiDraw.OrangeEdge(context, ComponentChrome);
        }
    }

    private static IEnumerable<IUiFocusTarget> AppendGlobe(MenuHost host, IEnumerable<IUiFocusTarget> items) {
        foreach (var item in items) {
            yield return item;
        }

        yield return host.Friends;
        yield return host.Globe;
    }
}
