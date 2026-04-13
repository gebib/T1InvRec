using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Widgets;

namespace T1InvRec.Tests.UI;

public sealed class UiCycleFieldTests {
    [Fact]
    public void HoverWheel_AppliesNextValueWithoutOpening() {
        var field = Field(["Low", "Medium", "High"], 0);
        var applied = new List<int>();
        field.Changed += applied.Add;

        field.Update(null!, Over(wheel: -120), Idle());

        Assert.Equal(1, field.Index);
        Assert.Equal([1], applied);
        Assert.Null(UiCycleField.Open);
    }

    [Fact]
    public void HoverWheel_WrapsAndSkipsUnavailable() {
        var field = Field(["A", "B", "C", "D"], 0);
        field.OptionAvailable = i => i != 1;
        var applied = new List<int>();
        field.Changed += applied.Add;

        field.Update(null!, Over(wheel: -120), Idle());
        Assert.Equal(2, field.Index);

        field.Update(null!, Over(wheel: 120), Idle());
        Assert.Equal(0, field.Index);

        field.Update(null!, Over(wheel: 120), Idle());
        Assert.Equal(3, field.Index);
        Assert.Equal([2, 0, 3], applied);
        Assert.Null(UiCycleField.Open);
    }

    [Fact]
    public void HoverWheel_AppliesWhenPointerIsFrozen() {
        var field = Field(["Off", "On"], 0);
        var frozen = new UiInputSnapshot(new Point(10, 10), false, PointerLive: false, WheelDelta: -120);

        field.Update(null!, frozen, Idle());

        Assert.Equal(1, field.Index);
        Assert.Null(UiCycleField.Open);
    }

    [Fact]
    public void HoverWheel_IgnoresPointerAwayFromButton() {
        var field = Field(["Off", "On"], 0);
        var away = new UiInputSnapshot(new Point(400, 400), false, WheelDelta: -120);

        field.Update(null!, away, Idle());

        Assert.Equal(0, field.Index);
    }

    private static UiCycleField Field(string[] options, int index) {
        return new UiCycleField {
            Bounds = new Rectangle(0, 0, 200, 40),
            Options = options,
            Index = index
        };
    }

    private static UiInputSnapshot Idle() {
        return new UiInputSnapshot(new Point(10, 10), false);
    }

    private static UiInputSnapshot Over(int wheel = 0, int horizontal = 0) {
        return new UiInputSnapshot(new Point(10, 10), false, WheelDelta: wheel, HorizontalWheelDelta: horizontal);
    }
}
