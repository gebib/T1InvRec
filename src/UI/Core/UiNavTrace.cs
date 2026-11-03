using System.Diagnostics;
using T1InvRec.UI.Social;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Core;

/// <summary>
///     Temporary menu-focus log. Writes to the OS console, Trace, and an optional sink
///     (the in-game <c>`</c> studio profiler).
/// </summary>
public static class UiNavTrace {
    private static string _lastFocus = "";
    private static string _lastHover = "";

    public static bool Enabled { get; set; } = true;

    public static Action<string>? Sink { get; set; }

    public static void Reset() {
        _lastFocus = "";
        _lastHover = "";
    }

    public static void Selected(
        string? screen,
        IUiFocusTarget? item,
        bool entered,
        bool keyOnGroup,
        int index) {
        WriteOnce(ref _lastFocus, Format("focus", screen, Describe(item, entered, keyOnGroup, index, pointer: false)));
    }

    public static void Hover(
        string? screen,
        IUiFocusTarget? item,
        bool entered,
        int index) {
        if (item is null) {
            return;
        }

        WriteOnce(ref _lastHover, Format("hover", screen, Describe(item, entered, keyOnGroup: false, index, pointer: true)));
    }

    public static void Interact(
        string kind,
        string? screen,
        IUiFocusTarget? item,
        bool entered,
        bool keyOnGroup,
        int index) {
        if (item is null) {
            return;
        }

        Write(Format(kind, screen, Describe(item, entered, keyOnGroup, index, pointer: true)));
    }

    public static string Describe(
        IUiFocusTarget? item,
        bool entered,
        bool keyOnGroup,
        int index,
        bool pointer = false) {
        if (item is null) {
            return "(none)";
        }

        var group = item.WheelScope is not null && item.GroupBounds.Width > 0;
        if (!pointer && group && keyOnGroup && !entered) {
            return "table (component)";
        }

        if (group && entered) {
            return $"table row {index} (entered)";
        }

        return item switch {
            UiButton button => $"button '{ButtonLabel(button)}'",
            UiTextField field => field.Editing
                ? $"text '{field.Text}' editing"
                : $"text '{(string.IsNullOrEmpty(field.Text) ? field.Placeholder : field.Text)}'",
            UiCycleField cycle => ReferenceEquals(UiCycleField.Open, cycle)
                ? $"dropdown '{cycle.Value}' open"
                : $"dropdown '{cycle.Value}'",
            UiCheckbox box => $"checkbox '{box.Label}'",
            SocialNick nick => $"name '{nick.Name}'",
            UiHotspot => group ? $"table row {index}" : $"hotspot {item.FocusBounds}",
            _ => item.GetType().Name
        };
    }

    private static string ButtonLabel(UiButton button) {
        if (!string.IsNullOrWhiteSpace(button.Text)) {
            return button.Text;
        }

        return string.IsNullOrWhiteSpace(button.Hint) ? "(unnamed)" : button.Hint;
    }

    private static string Format(string kind, string? screen, string detail) {
        return $"[{screen ?? "menu"}] {kind} {detail}";
    }

    private static void WriteOnce(ref string last, string line) {
        if (!Enabled || line == last) {
            return;
        }

        last = line;
        Write(line);
    }

    private static void Write(string line) {
        if (!Enabled) {
            return;
        }

        Console.WriteLine(line);
        Trace.WriteLine(line);
        Sink?.Invoke(line);
    }
}
