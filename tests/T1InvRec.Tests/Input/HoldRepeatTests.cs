using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class HoldRepeatTests {
    [Fact]
    public void Extra_WaitsForDelayThenPulses() {
        var repeat = new HoldRepeat();
        Assert.Equal(0, repeat.Extra(true, 0.05f));
        Assert.Equal(0, repeat.Extra(true, 0.10f));
        Assert.True(repeat.Extra(true, 0.10f) >= 1);
        Assert.Equal(0, repeat.Extra(true, 0.01f));
        Assert.Equal(1, repeat.Extra(true, 0.04f));
    }

    [Fact]
    public void Extra_ResetsOnRelease() {
        var repeat = new HoldRepeat();
        Assert.True(repeat.Extra(true, HoldRepeat.DelaySeconds + 0.01f) >= 1);
        Assert.Equal(0, repeat.Extra(false, 0.05f));
        Assert.Equal(0, repeat.Extra(true, 0.05f));
    }

    [Fact]
    public void MenuEscape_RepeatsWhileHeld_DoesNotRepeatInGameplay() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var menu = new InputContextStack();
        menu.SetBase(InputContext.Menu);
        matcher.Poll(menu, [], false, false, false, [], TimeSpan.Zero);
        var first = matcher.Poll(menu, ["Escape"], false, false, false, [], TimeSpan.FromMilliseconds(16));
        Assert.Equal(1, first.Count(e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed));

        var heldShort = matcher.Poll(menu, ["Escape"], false, false, false, [], TimeSpan.FromMilliseconds(80));
        Assert.DoesNotContain(heldShort, e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed);

        var heldLong = matcher.Poll(menu, ["Escape"], false, false, false, [], TimeSpan.FromMilliseconds(300));
        Assert.Contains(heldLong, e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed);

        var game = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        game.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        game.Poll(stack, ["Escape"], false, false, false, [], TimeSpan.FromMilliseconds(16));
        var gameHold = game.Poll(stack, ["Escape"], false, false, false, [], TimeSpan.FromMilliseconds(400));
        Assert.DoesNotContain(gameHold, e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed);
    }
}
