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
    public void ActivatePressed_CountsMiddleClick() {
        var previous = new UiInputSnapshot(Point.Zero, false);
        var middle = new UiInputSnapshot(Point.Zero, false, MiddleDown: true);
        Assert.True(middle.ActivatePressed(previous));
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
