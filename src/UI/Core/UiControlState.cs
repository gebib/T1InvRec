namespace T1InvRec.UI.Core;

/// <summary>
///     Uniform control states. Atlas buttons swap the named frame at native size
///     (<c>normal</c> / <c>hover</c> / <c>pressed</c> / <c>disabled</c> / <c>locked</c>).
///     Tint is only used when that state frame is missing, or for non-atlas chrome.
/// </summary>
public enum UiControlState {
    Default,
    Hover,
    Active,
    Disabled,
    Locked
}
