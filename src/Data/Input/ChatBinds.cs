namespace T1InvRec.Data.Input;

/// <summary>
///     Conventional chat chords (Enter, Shift+Enter, Y, U) only when that key is free.
///     User remaps always win — we never steal a chord already in the layout.
/// </summary>
public static class ChatBinds {
    public static void EnsureConventions(InputLayout layout) {
        TryAdd(layout, InputAction.Chat, "Y");
        TryAdd(layout, InputAction.TeamChat, "Enter", shift: true);
        TryAdd(layout, InputAction.TeamChat, "U");
    }

    private static void TryAdd(InputLayout layout, InputAction action, string key, bool shift = false) {
        if (layout.Bindings.Any(binding =>
                string.Equals(binding.Key, key, StringComparison.OrdinalIgnoreCase)
                && binding.Ctrl == false
                && binding.Shift == shift
                && binding.Alt == false
                && !binding.Hold
                && Math.Max(1, binding.Taps) == 1
                && binding.Contexts.Contains(InputContext.Gameplay))) {
            return;
        }

        var candidate = new InputBinding {
            Action = action,
            Key = key,
            Shift = shift,
            Contexts = [InputContext.Gameplay]
        };
        if (BindingClash.ChordTaken(layout, new MenuKeyLayout(), candidate)) {
            return;
        }

        layout.Bindings.Add(candidate);
    }
}
