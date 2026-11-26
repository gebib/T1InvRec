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
    public void Escape_ClosesTextBeforePause() {
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleText(stack);
        Assert.Equal(InputContext.Text, stack.Top);
        Assert.Equal(PauseOrBackResult.CloseText, InputRouter.ResolvePauseOrBack(stack));
        Assert.Equal(InputContext.Gameplay, stack.Top);
    }

    [Fact]
    public void GameplayKeys_DoNotFireWhileTyping() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleText(stack);
        var blocked = matcher.Poll(stack, ["S"], false, false, false, [], TimeSpan.FromSeconds(1));
        Assert.DoesNotContain(blocked, e => e.Action == InputAction.Stop);
        var esc = matcher.Poll(stack, ["Escape"], false, false, false, [], TimeSpan.FromSeconds(2));
        Assert.Contains(esc, e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed);
    }

    [Fact]
    public void GameplayMouse_StillFiresWithTerminalOpen() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        InputRouter.ToggleTerminal(stack);
        var pressed = matcher.Poll(stack, [], false, false, false, ["Left"], TimeSpan.FromMilliseconds(10));
        Assert.Contains(pressed, e => e.Action == InputAction.Select && e.Kind == InputEventKind.Pressed);
        Assert.DoesNotContain(pressed, e => e.Action == InputAction.Stop);
    }

    [Fact]
    public void GameplayT_BlockedWhenProfilerCapturesKeys() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleTerminal(stack);
        stack.OverlayCapturesKeys = true;
        var pressed = matcher.Poll(stack, ["T"], false, false, false, [], TimeSpan.FromSeconds(1));
        Assert.DoesNotContain(pressed, e => e.Action == InputAction.SelectType);
    }

    [Fact]
    public void GameplayT_FiresWhenProfilerDoesNotCaptureKeys() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleTerminal(stack);
        stack.OverlayCapturesKeys = false;
        var pressed = matcher.Poll(stack, ["T"], false, false, false, [], TimeSpan.FromSeconds(1));
        Assert.Contains(pressed, e => e.Action == InputAction.SelectType && e.Kind == InputEventKind.Pressed);
    }

    [Fact]
    public void GameplayKeys_FireWhenTerminalDoesNotCaptureKeys() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        InputRouter.ToggleTerminal(stack);
        stack.OverlayCapturesKeys = false;
        var stop = matcher.Poll(stack, ["S"], false, false, false, [], TimeSpan.FromSeconds(1));
        Assert.Contains(stop, e => e.Action == InputAction.Stop && e.Kind == InputEventKind.Pressed);
    }

    [Fact]
    public void GameplayMouse_StillFiresWhileTyping() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        InputRouter.ToggleText(stack);
        var pressed = matcher.Poll(stack, [], false, false, false, ["Left"], TimeSpan.FromMilliseconds(10));
        Assert.Contains(pressed, e => e.Action == InputAction.Select && e.Kind == InputEventKind.Pressed);
        Assert.DoesNotContain(pressed, e => e.Action == InputAction.Stop);
    }

    [Fact]
    public void MouseBack_OnMenu_IsPauseOrBack() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Menu);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var pressed = matcher.Poll(stack, [], false, false, false, ["XButton1"], TimeSpan.FromMilliseconds(10));
        Assert.Contains(pressed, e => e.Action == InputAction.PauseOrBack && e.Kind == InputEventKind.Pressed);
    }

    [Fact]
    public void MouseBack_OnGameplay_DoesNotPause() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var pressed = matcher.Poll(stack, [], false, false, false, ["XButton1"], TimeSpan.FromMilliseconds(10));
        Assert.DoesNotContain(pressed, e => e.Action == InputAction.PauseOrBack);
    }

    [Fact]
    public void MouseForward_OnMenu_IsMenuForward() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Menu);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var pressed = matcher.Poll(stack, [], false, false, false, ["XButton2"], TimeSpan.FromMilliseconds(10));
        Assert.Contains(pressed, e => e.Action == InputAction.MenuForward && e.Kind == InputEventKind.Pressed);
    }

    [Fact]
    public void ToggleTerminal_FiresInEveryContext() {
        foreach (var context in new[] { InputContext.Menu, InputContext.Gameplay, InputContext.Pause, InputContext.Terminal, InputContext.Text }) {
            var matcher = new InputMatcher(DefaultInputLayout.Create());
            var stack = new InputContextStack();
            stack.SetBase(context);
            var tilde = matcher.Poll(stack, ["OemTilde"], false, false, false, [], TimeSpan.FromSeconds(1));
            Assert.Contains(tilde, e => e.Action == InputAction.ToggleTerminal && e.Kind == InputEventKind.Pressed);

            var shiftTilde = new InputMatcher(DefaultInputLayout.Create());
            var wave = shiftTilde.Poll(stack, ["OemTilde"], false, true, false, [], TimeSpan.FromSeconds(2));
            Assert.Contains(wave, e => e.Action == InputAction.ToggleTerminal && e.Kind == InputEventKind.Pressed);

            var ctrlT = new InputMatcher(DefaultInputLayout.Create());
            var ctrlEvents = ctrlT.Poll(stack, ["T", "LeftControl", "LeftShift"], true, true, false, [], TimeSpan.FromSeconds(3));
            Assert.DoesNotContain(ctrlEvents, e => e.Action == InputAction.ToggleTerminal);
        }
    }

    [Fact]
    public void LeftClick_OnGameplay_EmitsSelectAndCommand() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var down = matcher.Poll(stack, [], false, false, false, ["Left"], TimeSpan.FromMilliseconds(16));
        Assert.Contains(down, e => e.Action == InputAction.Select && e.Kind == InputEventKind.Pressed);
        Assert.Contains(down, e => e.Action == InputAction.Command && e.Kind == InputEventKind.Pressed);
        Assert.Contains(down, e => e.Action == InputAction.BoxSelect && e.Kind == InputEventKind.Held);
        Assert.DoesNotContain(down, e => e.Action == InputAction.LassoSelect);
        var up = matcher.Poll(stack, [], false, false, false, [], TimeSpan.FromMilliseconds(32));
        Assert.Contains(up, e => e.Kind == InputEventKind.Released && e.Action is InputAction.Select or InputAction.Command);
    }

    [Fact]
    public void MiddleHold_OnGameplay_EmitsLassoSelect() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var down = matcher.Poll(stack, [], false, false, false, ["Middle"], TimeSpan.FromMilliseconds(16));
        Assert.Contains(down, e => e.Action == InputAction.LassoSelect && e.Kind == InputEventKind.Held);
        Assert.DoesNotContain(down, e => e.Action == InputAction.BoxSelect);
    }

    [Fact]
    public void ArrowHold_OnGameplay_EmitsCameraPan() {
        var matcher = new InputMatcher(DefaultInputLayout.Create());
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero);
        var held = matcher.Poll(stack, ["Up"], false, false, false, [], TimeSpan.FromMilliseconds(16));
        Assert.Contains(held, e => e.Action == InputAction.CameraPanUp && e.Kind == InputEventKind.Held);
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
