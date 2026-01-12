namespace T1InvRec.Data.Input;

/// <summary>
///     Conventional text-field chords. Frozen — not remappable, and only live while a field / chat / terminal is typing.
/// </summary>
public enum TextEditAction {
    MoveLeft,
    MoveRight,
    MoveWordLeft,
    MoveWordRight,
    MoveHome,
    MoveEnd,
    SelectLeft,
    SelectRight,
    SelectWordLeft,
    SelectWordRight,
    SelectHome,
    SelectEnd,
    SelectAll,
    Backspace,
    Delete,
    DeleteWordBack,
    DeleteWordForward,
    Copy,
    Cut,
    Paste,
    Undo,
    Redo
}

public sealed class TextEditBinding {
    public TextEditAction Action { get; set; }
    public string Key { get; set; } = "";
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
}
