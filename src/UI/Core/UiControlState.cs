namespace T1InvRec.UI.Core;

/// <summary>
///     Uniform control states. Visuals come from tinting one source asset, never from
///     loading a unique texture per state.
/// </summary>
public enum UiControlState {
    Default,
    Hover,
    Active,
    Disabled,
    Locked
}
