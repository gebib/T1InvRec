using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class InputRouterTests {
    [Fact]
    public void Escape_ClosesTerminalFirst() {
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleTerminal(stack);
        Assert.Equal(InputContext.Terminal, stack.Top);
        Assert.Equal(PauseOrBackResult.CloseTerminal, InputRouter.ResolvePauseOrBack(stack));
        Assert.Equal(InputContext.Gameplay, stack.Top);
    }

    [Fact]
    public void Escape_PausesGameplayThenResumes() {
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        Assert.Equal(PauseOrBackResult.PauseGameplay, InputRouter.ResolvePauseOrBack(stack));
        Assert.Equal(InputContext.Pause, stack.Top);
        Assert.Equal(PauseOrBackResult.ResumeGameplay, InputRouter.ResolvePauseOrBack(stack));
        Assert.Equal(InputContext.Gameplay, stack.Top);
    }

    [Fact]
    public void Escape_OnMenu_IsBackNeverQuit() {
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Menu);
        Assert.Equal(PauseOrBackResult.MenuBack, InputRouter.ResolvePauseOrBack(stack));
        Assert.Equal(InputContext.Menu, stack.Top);
    }

    [Fact]
    public void TopContext_Wins_GameplayKeysDoNotFireInTerminal() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        var stop = matcher.Poll(stack, ["S"], false, false, false, [], TimeSpan.FromSeconds(1));
        Assert.Contains(stop, e => e.Action == InputAction.Stop && e.Kind == InputEventKind.Pressed);

        InputRouter.ToggleTerminal(stack);
        var blocked = matcher.Poll(stack, ["S"], false, false, false, [], TimeSpan.FromSeconds(2));
        Assert.DoesNotContain(blocked, e => e.Action == InputAction.Stop);
    }

    [Fact]
    public void ToggleTerminal_FiresInEveryContext() {
        foreach (var context in new[] { InputContext.Menu, InputContext.Gameplay, InputContext.Pause }) {
            var matcher = new InputMatcher(DefaultInputLayout.Create());
            var stack = new InputContextStack();
            stack.SetBase(context);
            var events = matcher.Poll(stack, ["T", "LeftControl", "LeftShift"], true, true, false, [], TimeSpan.FromSeconds(1));
            Assert.Contains(events, e => e.Action == InputAction.ToggleTerminal && e.Kind == InputEventKind.Pressed);
        }
    }

    [Fact]
    public void DoubleTapT_EmitsSelectTypeThenSelectTypeAll() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var first = matcher.Poll(stack, ["T"], false, false, false, [], TimeSpan.FromMilliseconds(10));
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.FromMilliseconds(20));
        var second = matcher.Poll(stack, ["T"], false, false, false, [], TimeSpan.FromMilliseconds(80));
        Assert.Contains(first, e => e.Action == InputAction.SelectType);
        Assert.Contains(second, e => e.Action == InputAction.SelectTypeAll);
        Assert.DoesNotContain(second, e => e.Action == InputAction.SelectType);
    }
}
