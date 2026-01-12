namespace T1InvRec.Data.Input;

/// <summary>
///     Hands-free menu chords. Frozen Windows-style keys, separate from remappable <see cref="InputAction" /> gameplay binds.
/// </summary>
public enum MenuAction {
    Confirm,
    FocusNext,
    FocusPrev,
    MoveUp,
    MoveDown,
    MoveLeft,
    MoveRight,
    CloseTab,
    ReopenTab,
    NextTab,
    PrevTab,
    Refresh,
    NewItem,
    Delete,
    Home,
    End,
    EditCell,
    OpenList,
    SelectRow,
    PageUp,
    PageDown,
    JumpStart,
    JumpEnd
}

public sealed class MenuBinding {
    public MenuAction Action { get; set; }
    public string Key { get; set; } = "";
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
}

public sealed class MenuKeyLayout {
    public int Version { get; set; } = 1;
    public string Source { get; set; } = "menu-chords";
    public List<MenuBinding> Bindings { get; set; } = [];
}

public readonly record struct MenuNavHeld(
    bool Confirm = false,
    bool FocusNext = false,
    bool FocusPrev = false,
    bool Up = false,
    bool Down = false,
    bool Left = false,
    bool Right = false,
    bool CloseTab = false,
    bool ReopenTab = false,
    bool NextTab = false,
    bool PrevTab = false,
    bool Refresh = false,
    bool NewItem = false,
    bool Delete = false,
    bool Home = false,
    bool End = false,
    bool EditCell = false,
    bool OpenList = false,
    bool SelectRow = false,
    bool PageUp = false,
    bool PageDown = false,
    bool JumpStart = false,
    bool JumpEnd = false);
