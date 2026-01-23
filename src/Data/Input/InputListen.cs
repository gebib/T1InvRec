namespace T1InvRec.Data.Input;

/// <summary>
///     Device polling is allowed only while the game window is the OS foreground window.
/// </summary>
public static class InputListen {
    public static bool WindowActive { get; set; } = true;
}
