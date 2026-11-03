namespace T1InvRec.Data.Input;

/// <summary>In-match RTS binds are remappable. Menu chords, typing, Esc / mouse browse, and the studio profiler are frozen.</summary>
public static class GameplayBinds {
    public static bool IsFrozenMeta(InputAction action) {
        return action is InputAction.PauseOrBack or InputAction.ToggleTerminal
            or InputAction.MenuScroll or InputAction.MenuForward;
    }

    public static bool IsRemappable(InputBinding binding) {
        if (IsFrozenMeta(binding.Action)) {
            return false;
        }

        return binding.Contexts.Count == 0
               || binding.Contexts.Contains(InputContext.Gameplay)
               || binding.Contexts.Contains(InputContext.Always);
    }

    public static IReadOnlyList<InputAction> Unique(InputLayout layout) {
        return layout.Bindings
            .Where(IsRemappable)
            .Select(b => b.Action)
            .Distinct()
            .ToList();
    }

    public static IEnumerable<InputBinding> For(InputLayout layout, InputAction action) {
        return layout.Bindings.Where(b => b.Action == action && IsRemappable(b));
    }

    /// <summary>
    ///     User remaps keep one chord per action. Optional <paramref name="steal"/> bindings are
    ///     unbound first so the new chord is not shared.
    /// </summary>
    public static void ApplyCapture(
        InputLayout layout,
        InputAction action,
        InputBinding captured,
        IEnumerable<InputBinding>? steal = null) {
        if (steal is not null) {
            Unbind(layout, steal);
        }

        captured.Action = action;
        if (captured.Contexts.Count == 0) {
            captured.Contexts = [InputContext.Gameplay];
        }

        var existing = layout.Bindings.Where(b => b.Action == action && IsRemappable(b)).ToList();
        captured.Slot = existing.Count == 1 ? existing[0].Slot : captured.Slot;
        foreach (var old in existing) {
            layout.Bindings.Remove(old);
        }

        layout.Bindings.Add(captured);
    }

    public static void Unbind(InputLayout layout, IEnumerable<InputBinding> taken) {
        var actions = taken.Select(b => b.Action).Distinct().ToList();
        foreach (var binding in taken.ToList()) {
            layout.Bindings.Remove(binding);
        }

        foreach (var action in actions) {
            if (For(layout, action).Any()) {
                continue;
            }

            layout.Bindings.Add(new InputBinding { Action = action, Contexts = [InputContext.Gameplay] });
        }
    }

    public static string DisplayName(InputAction action, InputLabels? labels = null) {
        return (labels ?? InputLabels.English).Bind(action);
    }
}
