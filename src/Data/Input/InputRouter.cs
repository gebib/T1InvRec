namespace T1InvRec.Data.Input;

public enum PauseOrBackResult {
    CloseTerminal,
    PauseGameplay,
    ResumeGameplay,
    MenuBack
}

/// <summary>
///     Esc and Ctrl+Shift+T rules from PT-03. Quit is never produced here.
/// </summary>
public static class InputRouter {
    public static PauseOrBackResult ResolvePauseOrBack(InputContextStack stack) {
        if (stack.TerminalOpen && stack.TryPop(InputContext.Terminal)) {
            return PauseOrBackResult.CloseTerminal;
        }

        if (stack.Top == InputContext.Gameplay) {
            stack.Push(InputContext.Pause);
            return PauseOrBackResult.PauseGameplay;
        }

        if (stack.Top == InputContext.Pause && stack.TryPop(InputContext.Pause)) {
            return PauseOrBackResult.ResumeGameplay;
        }

        return PauseOrBackResult.MenuBack;
    }

    public static bool ToggleTerminal(InputContextStack stack) {
        if (stack.TerminalOpen) {
            return stack.TryPop(InputContext.Terminal);
        }

        stack.Push(InputContext.Terminal);
        return true;
    }
}
