namespace T1InvRec.Data.Input;

/// <summary>
///     Hard-coded Windows-style typing chords. Not written to JSON and not shown as remappable Options rows.
/// </summary>
public static class TextEditMap {
    public static IReadOnlyList<TextEditBinding> Bindings { get; } = Create();

    public static bool Mutates(TextEditAction action) {
        return action is TextEditAction.Backspace
            or TextEditAction.Delete
            or TextEditAction.DeleteWordBack
            or TextEditAction.DeleteWordForward
            or TextEditAction.Paste
            or TextEditAction.Cut
            or TextEditAction.Undo
            or TextEditAction.Redo;
    }

    public static bool Repeats(TextEditAction action) {
        return action is TextEditAction.MoveLeft
            or TextEditAction.MoveRight
            or TextEditAction.MoveWordLeft
            or TextEditAction.MoveWordRight
            or TextEditAction.MoveHome
            or TextEditAction.MoveEnd
            or TextEditAction.SelectLeft
            or TextEditAction.SelectRight
            or TextEditAction.SelectWordLeft
            or TextEditAction.SelectWordRight
            or TextEditAction.SelectHome
            or TextEditAction.SelectEnd
            or TextEditAction.Backspace
            or TextEditAction.Delete
            or TextEditAction.DeleteWordBack
            or TextEditAction.DeleteWordForward;
    }

    public static TextEditAction? Match(IReadOnlyCollection<string> keysDown, bool ctrl, bool shift, bool alt) {
        if (keysDown.Count == 0) {
            return null;
        }

        var set = new HashSet<string>(keysDown, StringComparer.OrdinalIgnoreCase);
        foreach (var binding in Bindings) {
            if (binding.Ctrl != ctrl || binding.Shift != shift || binding.Alt != alt) {
                continue;
            }

            if (set.Contains(binding.Key)) {
                return binding.Action;
            }
        }

        return null;
    }

    public static string FormatList(TextEditAction action, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        return InputChord.JoinAlternates(Bindings.Where(b => b.Action == action).Select(b => Format(b, labels)));
    }

    public static IEnumerable<TextEditAction> UniqueActions() {
        return Bindings.Select(b => b.Action).Distinct();
    }

    public static string Format(TextEditBinding binding, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        var chord = labels.Key(binding.Key);
        if (binding.Alt) {
            chord = labels.Alt + "+" + chord;
        }

        if (binding.Shift) {
            chord = labels.Shift + "+" + chord;
        }

        if (binding.Ctrl) {
            chord = labels.Ctrl + "+" + chord;
        }

        return chord;
    }

    private static List<TextEditBinding> Create() {
        var list = new List<TextEditBinding>();
        Bind(list, TextEditAction.SelectAll, "A", ctrl: true);
        Bind(list, TextEditAction.Copy, "C", ctrl: true);
        Bind(list, TextEditAction.Cut, "X", ctrl: true);
        Bind(list, TextEditAction.Paste, "V", ctrl: true);
        Bind(list, TextEditAction.Redo, "Z", ctrl: true, shift: true);
        Bind(list, TextEditAction.Undo, "Z", ctrl: true);
        Bind(list, TextEditAction.Redo, "Y", ctrl: true);
        Bind(list, TextEditAction.Undo, "Back", alt: true);
        Bind(list, TextEditAction.Copy, "Insert", ctrl: true);
        Bind(list, TextEditAction.Paste, "Insert", shift: true);
        Bind(list, TextEditAction.Cut, "Delete", shift: true);
        Bind(list, TextEditAction.SelectWordLeft, "Left", ctrl: true, shift: true);
        Bind(list, TextEditAction.SelectWordRight, "Right", ctrl: true, shift: true);
        Bind(list, TextEditAction.MoveWordLeft, "Left", ctrl: true);
        Bind(list, TextEditAction.MoveWordRight, "Right", ctrl: true);
        Bind(list, TextEditAction.SelectHome, "Home", ctrl: true, shift: true);
        Bind(list, TextEditAction.SelectEnd, "End", ctrl: true, shift: true);
        Bind(list, TextEditAction.MoveHome, "Home", ctrl: true);
        Bind(list, TextEditAction.MoveEnd, "End", ctrl: true);
        Bind(list, TextEditAction.SelectHome, "Home", shift: true);
        Bind(list, TextEditAction.SelectEnd, "End", shift: true);
        Bind(list, TextEditAction.SelectLeft, "Left", shift: true);
        Bind(list, TextEditAction.SelectRight, "Right", shift: true);
        Bind(list, TextEditAction.DeleteWordBack, "Back", ctrl: true);
        Bind(list, TextEditAction.DeleteWordForward, "Delete", ctrl: true);
        Bind(list, TextEditAction.MoveHome, "Home");
        Bind(list, TextEditAction.MoveEnd, "End");
        Bind(list, TextEditAction.MoveLeft, "Left");
        Bind(list, TextEditAction.MoveRight, "Right");
        Bind(list, TextEditAction.Backspace, "Back");
        Bind(list, TextEditAction.Delete, "Delete");
        return list;
    }

    private static void Bind(
        List<TextEditBinding> list,
        TextEditAction action,
        string key,
        bool ctrl = false,
        bool shift = false,
        bool alt = false) {
        list.Add(new TextEditBinding {
            Action = action,
            Key = key,
            Ctrl = ctrl,
            Shift = shift,
            Alt = alt
        });
    }
}
