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
    public void FocusList_ArrowSkipsTableUntilEnter() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var back = Spot(0, 400);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB, back);
        list.Focus(cellA);

        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(back.Focused);
        Assert.False(cellB.Focused);
        Assert.False(list.Entered(table));

        list.Focus(cellA);
        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));
        Assert.True(cellA.Focused);

        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(cellB.Focused);
        Assert.False(back.Focused);
    }

    [Fact]
    public void FocusList_SecondEnterClicksRow() {
        var table = new object();
        var fired = false;
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        cellA.Clicked += () => fired = true;
        var list = new UiFocusList();
        list.Set(cellA, cellB);
        list.Focus(cellA);

        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.False(fired);
        Assert.True(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(fired);
    }

    [Fact]
    public void FocusList_EscapeLeavesTable() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB);
        list.Focus(cellA);
        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));
        Assert.True(list.TryLeaveScope());
        Assert.False(list.Entered(table));
        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(cellA.Focused);
    }

    [Fact]
    public void FocusList_EscapeLeavesTableWithoutSelectingARow() {
        var table = new object();
        var fired = false;
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var play = Spot(200, 0);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        cellA.GroupBounds = new Rectangle(0, 0, 40, 120);
        cellB.GroupBounds = new Rectangle(0, 0, 40, 120);
        cellA.Clicked += () => fired = true;
        var list = new UiFocusList();
        list.Set(cellA, cellB, play);
        list.Focus(cellA);

        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));
        Assert.True(cellA.Focused);
        Assert.False(fired);

        Assert.True(list.TryLeaveScope());
        Assert.False(list.Entered(table));
        Assert.False(fired);
        Assert.False(cellA.Focused);
        Assert.False(cellB.Focused);
        Assert.True(list.ComponentChrome.Width > 0);

        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(play.Focused);
        Assert.False(list.Entered(table));
    }

    [Fact]
    public void FocusList_EscapeEndsTextEditAndKeepsTheField() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "name" };
        var below = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(field, below);
        list.Focus(field);
        field.BeginEdit();
        Assert.True(list.TryLeaveScope());
        Assert.True(field.Focused);
        Assert.False(field.Editing);
        Assert.False(below.Focused);
    }

    [Fact]
    public void FocusList_EscapeClosesDropdownAndKeepsTheField() {
        var field = new UiCycleField { Bounds = new Rectangle(0, 0, 160, 40), Options = ["All maps", "Hilo"] };
        var below = Spot(0, 80);
        field.Index = 0;
        var list = new UiFocusList();
        list.Set(field, below);
        list.Focus(field);
        field.OpenList();
        Assert.True(ReferenceEquals(UiCycleField.Open, field));
        Assert.True(list.TryLeaveScope());
        Assert.Null(UiCycleField.Open);
        Assert.True(field.Focused);
        Assert.False(below.Focused);
        UiCycleField.CloseOpen();
    }

    [Fact]
    public void FocusList_ArrowIgnoresHoverOnTable() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var back = Spot(0, 400);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB, back);
        list.Focus(cellA);

        var overB = new Point(10, 90);
        var down = new UiInputSnapshot(overB, false, DownDown: true);
        var idle = new UiInputSnapshot(overB, false);
        list.Update(down, idle);
        Assert.True(back.Focused);
        Assert.False(cellB.Focused);
    }

    [Fact]
    public void FocusList_WheelAwayFromTableTravels() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var back = Spot(0, 400);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB, back);
        list.Focus(cellA);

        var overBack = new UiInputSnapshot(new Point(10, 410), false, WheelDelta: -120);
        var previous = new UiInputSnapshot(new Point(10, 410), false);
        list.Update(overBack, previous);
        Assert.True(back.Focused);
        Assert.False(cellB.Focused);
    }

    [Fact]
    public void FocusList_WheelOverClosedTableStaysOnTable() {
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
        Assert.False(cellB.Focused);
        Assert.False(back.Focused);
        Assert.False(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));
        list.Update(Snap(wheel: -120), default);
        Assert.True(cellB.Focused);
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
    public void FocusList_TabTreatsTableAsOneComponent() {
        var table = new object();
        var search = Spot(0, 0);
        var cellA = Spot(0, 80);
        var cellB = Spot(0, 120);
        var play = Spot(200, 80);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        cellA.GroupBounds = new Rectangle(0, 80, 40, 80);
        cellB.GroupBounds = new Rectangle(0, 80, 40, 80);
        var list = new UiFocusList();
        list.Set(search, cellA, cellB, play);
        list.Focus(search);

        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), default);
        Assert.False(cellA.Focused);
        Assert.False(cellB.Focused);
        Assert.False(play.Focused);
        Assert.True(list.ComponentChrome.Width > 0);
        Assert.False(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), default);
        Assert.True(play.Focused);
        Assert.False(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), default);
        Assert.True(search.Focused);
    }

    [Fact]
    public void FocusList_TabExitsActiveTableThenMovesOn() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        var play = Spot(200, 0);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB, play);
        list.Focus(cellA);
        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));
        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(cellB.Focused);

        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), default);
        Assert.False(list.Entered(table));
        Assert.True(play.Focused);
    }

    [Fact]
    public void FocusList_ClickOutsideLeavesTable() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        var list = new UiFocusList();
        list.Set(cellA, cellB);
        list.Focus(cellA);
        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));

        var away = new Point(800, 800);
        list.Update(new UiInputSnapshot(away, true), new UiInputSnapshot(away, false));
        Assert.False(list.Entered(table));
    }

    [Fact]
    public void FocusList_SelectingRowReleasesArrows() {
        var table = new object();
        var fired = false;
        var cellA = Spot(0, 0);
        var play = Spot(200, 0);
        cellA.WheelScope = table;
        cellA.Clicked += () => fired = true;
        var list = new UiFocusList();
        list.Set(cellA, play);
        list.Focus(cellA);
        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default);
        Assert.True(fired);
        Assert.False(list.Entered(table));

        list.Update(new UiInputSnapshot(Point.Zero, false, RightDown: true), default);
        Assert.True(play.Focused);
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
    public void FocusList_SelectedTextField_ArrowsKeepNavigating() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "name" };
        var below = Spot(0, 80);
        var right = Spot(160, 0);
        var list = new UiFocusList();
        list.Set(field, below, right);
        list.Focus(field);

        list.Update(new UiInputSnapshot(Point.Zero, false, RightDown: true), default);
        Assert.True(right.Focused);
        Assert.False(field.Focused);
        list.Focus(field);
        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(below.Focused);
        Assert.False(field.Focused);
    }

    [Fact]
    public void FocusList_PointerOnTableRowFocusesThatRow() {
        var table = new object();
        var cellA = Spot(0, 0);
        var cellB = Spot(0, 80);
        cellA.WheelScope = table;
        cellB.WheelScope = table;
        cellA.GroupBounds = new Rectangle(0, 0, 40, 120);
        cellB.GroupBounds = new Rectangle(0, 0, 40, 120);
        var list = new UiFocusList();
        list.Set(cellA, cellB);
        list.Focus(cellA);

        var overB = new UiInputSnapshot(new Point(10, 90), false);
        var fromA = new UiInputSnapshot(new Point(10, 10), false);
        list.Update(overB, fromA);
        Assert.True(cellB.Focused);
        Assert.False(cellA.Focused);
        Assert.Equal(0, list.ComponentChrome.Width);
    }

    [Fact]
    public void FocusList_EditingTextField_LeftStays_DownLeaves() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "name" };
        var below = Spot(0, 80);
        var right = Spot(160, 0);
        var list = new UiFocusList();
        list.Set(field, below, right);
        list.Focus(field);
        field.BeginEdit();

        list.Update(new UiInputSnapshot(Point.Zero, false, RightDown: true), default);
        Assert.True(field.Focused);
        Assert.True(field.Editing);

        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(below.Focused);
        Assert.False(field.Focused);
        Assert.False(field.Editing);
    }

    [Fact]
    public void TextField_CapturesKeysOnlyWhileEditing() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "name", Focused = true };
        Assert.False(field.CaptureTextEdit);
        Assert.False(field.CaptureHorizontalArrows);
        Assert.True(UiTextField.BeginEditPressed(new UiInputSnapshot(Point.Zero, false, ConfirmDown: true), default));
        Assert.True(UiTextField.BeginEditPressed(new UiInputSnapshot(Point.Zero, false, EditCellDown: true), default));
        field.BeginEdit();
        Assert.True(field.Editing);
        Assert.True(field.CaptureTextEdit);
        field.Focused = false;
        Assert.False(field.Editing);
        Assert.False(field.CaptureTextEdit);
    }

    [Fact]
    public void FocusList_PointerLockedField_DownStays() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "name" };
        var below = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(field, below);
        list.Focus(field);
        field.BeginEdit(gateChars: true, pointerLocked: true);

        list.Update(new UiInputSnapshot(Point.Zero, false, DownDown: true), default);
        Assert.True(field.Focused);
        Assert.True(field.Editing);
        Assert.True(field.PointerLocked);
        Assert.False(below.Focused);
    }

    [Fact]
    public void TextField_PlaceholderSitsOnTheLeftLikeTypedText() {
        var origin = UiTextField.AlignFieldText(new Rectangle(48, 148, 420, 40), textWidth: 180, glyphHeight: 14, centerX: false);
        Assert.Equal(48 + 10, origin.X);
        Assert.Equal(148 + 1 + (38 - 14) / 2f, origin.Y);
    }

    [Fact]
    public void TextField_TypedTextStaysLeftAndSharesRow() {
        var origin = UiTextField.AlignFieldText(new Rectangle(48, 148, 420, 40), textWidth: 80, glyphHeight: 14, centerX: false);
        Assert.Equal(48 + 10, origin.X);
        Assert.Equal(148 + 1 + (38 - 14) / 2f, origin.Y);
    }

    [Fact]
    public void TextField_TypedCharStartsEditWhenFocused() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "", Focused = true };
        field.AcceptChar('h');
        Assert.True(field.Editing);
        Assert.Equal("h", field.Text);
        var emoji = char.ConvertFromUtf32(0x1F31F);
        field.AcceptChar(emoji[0]);
        field.AcceptChar(emoji[1]);
        Assert.Equal("h" + emoji, field.Text);
        field.AcceptString(char.ConvertFromUtf32(0x1F600));
        Assert.EndsWith(char.ConvertFromUtf32(0x1F600), field.Text);
        field.AcceptChar('\uFFFD');
        Assert.DoesNotContain('\uFFFD', field.Text);
    }

    [Fact]
    public void TextField_TypedCharIgnoredWhenIdle() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "" };
        field.AcceptChar('h');
        Assert.False(field.Editing);
        Assert.Equal("", field.Text);
    }

    [Fact]
    public void FocusList_LeaveTextEndsEditAndStaysOnField() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "q" };
        var below = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(field, below);
        list.Focus(field);
        field.BeginEdit();
        list.LeaveText = true;
        list.Update(default, default);
        Assert.True(field.Focused);
        Assert.False(field.Editing);
        Assert.False(below.Focused);
    }

    [Fact]
    public void FocusList_TabStillLeavesTextField() {
        var field = new UiTextField { Bounds = new Rectangle(0, 0, 120, 32), Text = "q" };
        var below = Spot(0, 80);
        var list = new UiFocusList();
        list.Set(field, below);
        list.Focus(field);
        list.Update(new UiInputSnapshot(Point.Zero, false, TabDown: true), default);
        Assert.True(below.Focused);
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
    public void NavTrace_UsesButtonHintWhenTextIsEmpty() {
        var friends = new UiButton { Bounds = new Rectangle(0, 0, 40, 40), Hint = "Friends" };
        Assert.Contains("Friends", UiNavTrace.Describe(friends, entered: false, keyOnGroup: false, index: 0), StringComparison.Ordinal);
    }

    [Fact]
    public void FocusList_LogsHoverAndClick() {
        var button = new UiButton { Bounds = new Rectangle(0, 0, 80, 40), Text = "Play" };
        var list = new UiFocusList();
        list.Set(button);
        var lines = new List<string>();
        UiNavTrace.Reset();
        UiNavTrace.Sink = lines.Add;
        try {
            var over = new UiInputSnapshot(new Point(10, 10), false);
            var away = new UiInputSnapshot(new Point(400, 400), false);
            list.Update(over, away);
            Assert.Contains(lines, line => line.Contains("hover", StringComparison.Ordinal) && line.Contains("Play", StringComparison.Ordinal));

            var click = new UiInputSnapshot(new Point(10, 10), true);
            list.Update(click, over);
            Assert.Contains(lines, line => line.Contains("click", StringComparison.Ordinal) && line.Contains("Play", StringComparison.Ordinal));
        } finally {
            UiNavTrace.Sink = null;
            UiNavTrace.Reset();
        }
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
