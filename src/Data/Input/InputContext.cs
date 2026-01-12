namespace T1InvRec.Data.Input;

/// <summary>
///     Input context stack. Top context wins. Always bindings fire in every context.
/// </summary>
public enum InputContext {
    Menu,
    Gameplay,
    Pause,
    Terminal,
    Text,
    Always
}
