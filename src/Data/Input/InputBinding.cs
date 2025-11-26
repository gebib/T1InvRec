namespace T1InvRec.Data.Input;

public enum InputEventKind {
    Pressed,
    Released,
    Held
}

/// <summary>
///     One chord: keyboard key name (MonoGame Keys enum name) and/or mouse button name.
/// </summary>
public sealed class InputBinding {
    public InputAction Action { get; set; }
    public string Key { get; set; } = "";
    public string Mouse { get; set; } = "";
    public bool Ctrl { get; set; }
    public bool Shift { get; set; }
    public bool Alt { get; set; }
    public bool Hold { get; set; }
    public int Taps { get; set; } = 1;
    public int Slot { get; set; }
    public List<InputContext> Contexts { get; set; } = [];
}

public sealed class InputEvent {
    public InputAction Action { get; init; }
    public InputEventKind Kind { get; init; }
    public int Slot { get; init; }
}

public sealed class InputLayout {
    public int Version { get; set; } = 1;
    public string Source { get; set; } = "gdd-section-9";
    public List<InputBinding> Bindings { get; set; } = [];

    public IEnumerable<InputAction> BoundActions() {
        return Bindings.Select(b => b.Action).Distinct();
    }
}
