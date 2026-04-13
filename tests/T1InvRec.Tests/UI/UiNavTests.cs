using Microsoft.Xna.Framework;
using T1InvRec.Data.Prefs;
using T1InvRec.UI.Core;
using T1InvRec.UI.Widgets;

namespace T1InvRec.Tests.UI;

public sealed class UiNavTests {
    [Fact]
    public void Notches_UsesWindowsDetent() {
        Assert.Equal(0, UiNav.Notches(0));
        Assert.Equal(1, UiNav.Notches(120));
        Assert.Equal(-1, UiNav.Notches(-120));
        Assert.Equal(2, UiNav.Notches(240));
        Assert.Equal(1, UiNav.Notches(30));
    }

    [Fact]
    public void WheelSteps_MatchesListWheelConvention() {
        Assert.Equal(0, UiNav.WheelSteps(Snap()));
        Assert.Equal(1, UiNav.WheelSteps(Snap(wheel: -120)));
        Assert.Equal(-1, UiNav.WheelSteps(Snap(wheel: 120)));
        Assert.Equal(1, UiNav.WheelSteps(Snap(horizontal: 120)));
        Assert.Equal(-1, UiNav.WheelSteps(Snap(horizontal: -120)));
        Assert.Equal(1, UiNav.WheelSteps(Snap(wheel: -120, horizontal: -120)));
    }

    [Fact]
    public void VerticalSteps_WheelUpMovesTowardPrevious() {
        var previous = default(UiInputSnapshot);
        Assert.Equal(-1, UiNav.VerticalSteps(Snap(wheel: 120), previous));
        Assert.Equal(1, UiNav.VerticalSteps(Snap(wheel: -120), previous));
    }

    [Fact]
    public void HorizontalSteps_TiltRightIsPositive() {
        var previous = default(UiInputSnapshot);
        Assert.Equal(1, UiNav.HorizontalSteps(Snap(horizontal: 120), previous));
        Assert.Equal(-1, UiNav.HorizontalSteps(Snap(horizontal: -120), previous));
    }

    [Fact]
    public void ListSteps_PrefersVerticalThenUsesHorizontal() {
        var previous = default(UiInputSnapshot);
        Assert.Equal(-1, UiNav.ListSteps(Snap(wheel: 120, horizontal: 120), previous));
        Assert.Equal(1, UiNav.ListSteps(Snap(horizontal: 120), previous));
    }

    [Fact]
    public void TryStepVisible_WrapsAtBothEnds() {
        Assert.True(UiNav.TryStepVisible(3, 0, 4, 10, 1, out var next, out var scroll));
        Assert.Equal(4, next);
        Assert.Equal(1, scroll);
        Assert.True(UiNav.TryStepVisible(0, 0, 4, 10, -1, out next, out scroll));
        Assert.Equal(9, next);
        Assert.Equal(6, scroll);
        Assert.True(UiNav.TryStepVisible(3, 6, 4, 10, 1, out next, out scroll));
        Assert.Equal(0, next);
        Assert.Equal(0, scroll);
        Assert.False(UiNav.TryStepVisible(0, 0, 4, 10, -1, out _, out _, wrap: false));
    }

    [Fact]
    public void PageTabs_CycleWrapsAndIgnoresEmpty() {
        var previous = default(UiInputSnapshot);
        var next = new UiInputSnapshot(Point.Zero, false, NextTabDown: true);
        var prev = new UiInputSnapshot(Point.Zero, false, PrevTabDown: true);
        var index = 1;
        Assert.True(UiPageTabs.TryCycle(ref index, 4, next, previous));
        Assert.Equal(2, index);
        Assert.True(UiPageTabs.TryCycle(ref index, 4, prev, previous));
        Assert.Equal(1, index);
        index = 3;
        Assert.True(UiPageTabs.TryCycle(ref index, 4, next, previous));
        Assert.Equal(0, index);
        index = 0;
        Assert.True(UiPageTabs.TryCycle(ref index, 4, prev, previous));
        Assert.Equal(3, index);
        Assert.False(UiPageTabs.TryCycle(ref index, 0, next, previous));
        Assert.False(UiPageTabs.TryCycle(ref index, 4, previous, previous));
    }

    [Fact]
    public void WrapIndex_LoopsBothDirections() {
        Assert.Equal(0, UiNav.WrapIndex(2, 3, 1));
        Assert.Equal(2, UiNav.WrapIndex(0, 3, -1));
        Assert.Equal(1, UiNav.WrapIndex(0, 3, 4));
    }

    [Fact]
    public void FocusList_VerticalWheelMovesLikeDownArrow() {
        var top = Spot(0, 0);
        var bottom = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(top, bottom);
        list.Focus(top);

        list.Update(Snap(wheel: -120), default);
        Assert.True(bottom.Focused);
        Assert.False(top.Focused);
    }

    [Fact]
    public void FocusList_HorizontalWheelMovesLikeRightArrow() {
        var left = Spot(0, 0);
        var right = Spot(80, 0);
        var list = new UiFocusList();
        list.Set(left, right);
        list.Focus(left);

        list.Update(Snap(horizontal: 120), default);
        Assert.True(right.Focused);
        Assert.False(left.Focused);
    }

    [Fact]
    public void FocusList_RepeatDownMovesLikeAnotherArrowPress() {
        var top = Spot(0, 0);
        var bottom = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(top, bottom);
        list.Focus(top);

        var held = new UiInputSnapshot(Point.Zero, false, DownDown: true, Repeat: UiNavRepeat.Down);
        var previous = new UiInputSnapshot(Point.Zero, false, DownDown: true);
        list.Update(held, previous);
        Assert.True(bottom.Focused);
    }

    [Fact]
    public void FocusList_DownOnLastItemWrapsToFirst() {
        var top = Spot(0, 0);
        var bottom = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(top, bottom);
        list.Focus(bottom);

        var down = new UiInputSnapshot(Point.Zero, false, DownDown: true);
        list.Update(down, default);
        Assert.True(top.Focused);
        Assert.False(bottom.Focused);
    }

    [Fact]
    public void FocusList_UpOnFirstItemWrapsToLast() {
        var top = Spot(0, 0);
        var bottom = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(top, bottom);
        list.Focus(top);

        var up = new UiInputSnapshot(new Point(0, 0), false, UpDown: true);
        list.Update(up, default);
        Assert.True(bottom.Focused);
        Assert.False(top.Focused);
    }

    [Fact]
    public void FocusList_WheelOverTableStaysInTable() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var back = Spot(0, 400);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB, back);
        list.Focus(cellA);

        list.Update(Snap(wheel: -120), default);
        Assert.True(cellB.Focused);
        Assert.False(back.Focused);

        var onB = new UiInputSnapshot(new Point(10, 90), false, WheelDelta: -120);
        var prevB = new UiInputSnapshot(new Point(10, 90), false);
        list.Update(onB, prevB);
        Assert.True(cellA.Focused);
        Assert.False(back.Focused);
    }

    [Fact]
    public void FocusList_WheelOverCapturePointerWheelStaysOnControl() {
        var table = new object();
        var dropdown = Spot(0, 0);
        var next = Spot(0, 80);
        dropdown.WheelScope = table;
        next.WheelScope = table;
        dropdown.CapturePointerWheel = true;
        var list = new UiFocusList();
        list.Set(dropdown, next);
        list.Focus(next);

        var over = new UiInputSnapshot(new Point(10, 10), false, WheelDelta: -120);
        var previous = new UiInputSnapshot(new Point(10, 10), false);
        list.Update(over, previous);
        Assert.True(dropdown.Focused);
        Assert.False(next.Focused);
    }

    [Fact]
    public void FocusList_IdlePointerOverTableDoesNotStealFromOtherControl() {
        var table = new object();
        var cell = Spot(0, 0);
        var globe = Spot(400, 0);
        cell.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cell, globe);
        list.Focus(globe);

        var overCell = new UiInputSnapshot(new Point(10, 10), false);
        var previous = new UiInputSnapshot(new Point(10, 10), false);
        list.Update(overCell, previous);
        Assert.True(globe.Focused);
        Assert.False(cell.Focused);
    }

    [Fact]
    public void FocusList_ArrowOffListSticksWhilePointerRestsOnRow() {
        var table = new object();
        var cell = Spot(0, 80);
        var globe = Spot(400, 0);
        cell.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cell, globe);
        list.Focus(cell);

        var overCell = new Point(10, 90);
        var right = new UiInputSnapshot(overCell, false, RightDown: true);
        var idle = new UiInputSnapshot(overCell, false);
        list.Update(right, idle);
        Assert.True(globe.Focused);

        list.Update(idle, right);
        Assert.True(globe.Focused);
        Assert.False(cell.Focused);
    }

    [Fact]
    public void FocusList_KeepsExactlyOneItemFocused() {
        var top = Spot(0, 0);
        var mid = Spot(0, 80);
        var bottom = Spot(0, 160);
        var list = new UiFocusList();
        list.Set(top, mid, bottom);
        list.Focus(mid);
        Assert.Equal(1, new[] { top, mid, bottom }.Count(s => s.Focused));

        var moved = new UiInputSnapshot(new Point(10, 10), false);
        var previous = new UiInputSnapshot(new Point(10, 170), false);
        list.Update(moved, previous);
        Assert.True(top.Focused);
        Assert.Equal(1, new[] { top, mid, bottom }.Count(s => s.Focused));
    }

    [Fact]
    public void FocusList_IdleHoverDoesNotStealKeyboardSelection() {
        var top = Spot(0, 0);
        var mid = Spot(0, 80);
        var bottom = Spot(0, 160);
        var list = new UiFocusList();
        list.Set(top, mid, bottom);
        list.Focus(mid);

        var overTop = new Point(10, 10);
        var down = new UiInputSnapshot(overTop, false, DownDown: true);
        var idle = new UiInputSnapshot(overTop, false);
        list.Update(down, idle);
        Assert.True(bottom.Focused);
        Assert.False(top.Focused);
        Assert.False(mid.Focused);
    }

    [Fact]
    public void FocusList_PointerMoveTakesOverFromKeyboard() {
        var top = Spot(0, 0);
        var bottom = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(top, bottom);
        list.Focus(bottom);

        var moved = new UiInputSnapshot(new Point(10, 10), false);
        var previous = new UiInputSnapshot(new Point(400, 400), false);
        list.Update(moved, previous);
        Assert.True(top.Focused);
        Assert.False(bottom.Focused);
    }

    [Fact]
    public void NextPointerLive_KeysFreezeHoverUntilMouseMoves() {
        var anchor = new Point(100, 100);
        var idle = new UiInputSnapshot(anchor, false);
        var down = new UiInputSnapshot(anchor, false, DownDown: true);
        Assert.False(UiNav.NextPointerLive(true, down, idle, ref anchor));
        Assert.Equal(new Point(100, 100), anchor);

        var jitter = new UiInputSnapshot(new Point(101, 101), false);
        Assert.False(UiNav.NextPointerLive(false, jitter, down, ref anchor));

        var moved = new UiInputSnapshot(new Point(120, 100), false);
        Assert.True(UiNav.NextPointerLive(false, moved, jitter, ref anchor));
    }

    [Fact]
    public void NextPointerLive_ClickReArmsHover() {
        var anchor = new Point(50, 50);
        var previous = new UiInputSnapshot(anchor, false, PointerLive: false);
        var click = new UiInputSnapshot(anchor, true, PointerLive: false);
        Assert.True(UiNav.NextPointerLive(false, click, previous, ref anchor));
    }

    [Fact]
    public void FocusList_FrozenPointerJitterDoesNotStealArrows() {
        var top = Spot(0, 0);
        var mid = Spot(0, 80);
        var bottom = Spot(0, 160);
        var list = new UiFocusList();
        list.Set(top, mid, bottom);
        list.Focus(mid);

        var down = new UiInputSnapshot(new Point(11, 10), false, DownDown: true, PointerLive: false);
        var previous = new UiInputSnapshot(new Point(10, 10), false, PointerLive: false);
        list.Update(down, previous);
        Assert.True(bottom.Focused);
        Assert.False(top.Focused);
    }

    [Fact]
    public void FocusList_MiddleClickActivatesHighlightedHotspot() {
        var fired = false;
        var row = Spot(0, 0);
        row.Clicked += () => fired = true;
        var other = Spot(200, 0);
        var list = new UiFocusList();
        list.Set(row, other);
        list.Focus(row);

        var away = new Point(800, 800);
        var previous = new UiInputSnapshot(away, false);
        var middle = new UiInputSnapshot(away, false, MiddleDown: true);
        list.Update(middle, previous);
        Assert.True(fired);
    }

    [Fact]
    public void FocusList_TabWrapsThroughEveryCanFocusItem() {
        var a = Spot(0, 0);
        var b = Spot(80, 0);
        var skipped = Spot(160, 0);
        skipped.Disabled = true;
        var c = Spot(240, 0);
        var list = new UiFocusList();
        list.Set(a, b, skipped, c);
        list.Focus(a);

        var previous = default(UiInputSnapshot);
        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), previous);
        Assert.True(b.Focused);
        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), previous);
        Assert.True(c.Focused);
        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), previous);
        Assert.True(a.Focused);
        list.Update(new UiInputSnapshot(Point.Zero, false, FocusPrevDown: true), previous);
        Assert.True(c.Focused);
    }

    [Fact]
    public void ActivatePressed_CountsConfirmAndMiddleClick() {
        var previous = new UiInputSnapshot(Point.Zero, false);
        var middle = new UiInputSnapshot(Point.Zero, false, MiddleDown: true);
        var space = new UiInputSnapshot(Point.Zero, false, ConfirmDown: true);
        Assert.True(middle.ActivatePressed(previous));
        Assert.True(space.ActivatePressed(previous));
        Assert.False(middle.PrimaryPressed(previous));
    }

    [Fact]
    public void PrefsClone_KeepsScrollInvert() {
        var prefs = new UserPrefs { InvertScrollVertical = true, InvertScrollHorizontal = true };
        var clone = prefs.Clone();
        Assert.True(clone.InvertScrollVertical);
        Assert.True(clone.InvertScrollHorizontal);
    }

    private static UiHotspot Spot(int x, int y) {
        return new UiHotspot { Bounds = new Rectangle(x, y, 40, 40), Visible = true };
    }

    private static UiInputSnapshot Snap(int wheel = 0, int horizontal = 0) {
        return new UiInputSnapshot(Point.Zero, false, WheelDelta: wheel, HorizontalWheelDelta: horizontal);
    }
}
