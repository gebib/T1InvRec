namespace T1InvRec.Data.Input;

/// <summary>
///     One physical chord must not fire two different actions. Extra chords for the same action are allowed.
/// </summary>
public static class BindingClash {
    public static IReadOnlyList<string> Find(InputLayout game, MenuKeyLayout menu) {
        var issues = new List<string>();
        FindWithinGame(game, issues);
        FindWithinMenu(menu, issues);
        FindAcross(game, menu, issues);
        return issues;
    }

    public static bool KeyboardTaken(
        InputLayout game,
        MenuKeyLayout menu,
        string key,
        bool ctrl,
        bool shift,
        bool alt,
        InputBinding? editingGame = null,
        MenuAction? editingMenu = null) {
        foreach (var binding in game.Bindings) {
            if (!SameKeyboard(binding, key, ctrl, shift, alt) || binding.Action == editingGame?.Action) {
                continue;
            }

            if (editingGame is not null && ContextsOverlap(binding, editingGame)) {
                return true;
            }

            if (editingMenu is not null && FiresOnMenu(binding)) {
                return true;
            }
        }

        foreach (var binding in menu.Bindings) {
            if (!SameMenu(binding, key, ctrl, shift, alt) || binding.Action == editingMenu) {
                continue;
            }

            if (editingMenu is not null) {
                return true;
            }

            if (editingGame is not null && FiresOnMenu(editingGame)) {
                return true;
            }
        }

        return false;
    }

    public static bool ChordTaken(
        InputLayout game,
        MenuKeyLayout menu,
        InputBinding candidate,
        InputBinding? editingGame = null) {
        if (InputChord.HasPad(candidate)) {
            var parts = PadTokens.Join(PadTokens.Parts(candidate.Pad));
            foreach (var binding in game.Bindings) {
                if (binding.Action == editingGame?.Action || !InputChord.HasPad(binding)) {
                    continue;
                }

                if (!string.Equals(PadTokens.Join(PadTokens.Parts(binding.Pad)), parts, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                if (candidate.PadIndex >= 0 && binding.PadIndex >= 0 && candidate.PadIndex != binding.PadIndex) {
                    continue;
                }

                if (binding.Hold != candidate.Hold) {
                    continue;
                }

                if (editingGame is not null && ContextsOverlap(binding, editingGame)) {
                    return true;
                }

                if (editingGame is null && ContextsOverlap(binding, candidate)) {
                    return true;
                }
            }

            return false;
        }

        if (!InputChord.HasKey(candidate) || InputChord.HasMouse(candidate)) {
            return false;
        }

        var key = PadTokens.Parts(candidate.Key).FirstOrDefault() ?? candidate.Key;
        return KeyboardTaken(game, menu, key, candidate.Ctrl, candidate.Shift, candidate.Alt, editingGame);
    }

    public static IReadOnlyList<InputBinding> RemappableConflicts(
        InputLayout game,
        InputBinding candidate,
        InputAction editing) {
        return game.Bindings
            .Where(binding =>
                binding.Action != editing
                && GameplayBinds.IsRemappable(binding)
                && !InputChord.IsEmpty(binding)
                && ContextsOverlap(binding, candidate)
                && InputChord.Overlaps(binding, candidate))
            .ToList();
    }

    public static bool Reserved(InputLayout game, InputBinding candidate) {
        foreach (var binding in game.Bindings) {
            if (!GameplayBinds.IsFrozenMeta(binding.Action)
                || InputChord.IsEmpty(binding)
                || !ContextsOverlap(binding, candidate)
                || !InputChord.Overlaps(binding, candidate)) {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool SameKeyboard(InputBinding binding, string key, bool ctrl, bool shift, bool alt) {
        return !string.IsNullOrEmpty(binding.Key)
               && KeyEquals(binding.Key, key)
               && binding.Ctrl == ctrl
               && binding.Shift == shift
               && binding.Alt == alt
               && !binding.Hold
               && Math.Max(1, binding.Taps) == 1;
    }

    private static bool SameMenu(MenuBinding binding, string key, bool ctrl, bool shift, bool alt) {
        return KeyEquals(binding.Key, key) && binding.Ctrl == ctrl && binding.Shift == shift && binding.Alt == alt;
    }

    private static void FindWithinGame(InputLayout game, List<string> issues) {
        var keyboard = game.Bindings.Where(b => !string.IsNullOrEmpty(b.Key)).ToList();
        for (var i = 0; i < keyboard.Count; i++) {
            for (var j = i + 1; j < keyboard.Count; j++) {
                var a = keyboard[i];
                var b = keyboard[j];
                if (a.Action == b.Action || !SameKeyboardChord(a, b) || !ContextsOverlap(a, b)) {
                    continue;
                }

                issues.Add($"{Format(a)} is {a.Action} and {b.Action}");
            }
        }
    }

    private static void FindWithinMenu(MenuKeyLayout menu, List<string> issues) {
        var bindings = menu.Bindings;
        for (var i = 0; i < bindings.Count; i++) {
            for (var j = i + 1; j < bindings.Count; j++) {
                var a = bindings[i];
                var b = bindings[j];
                if (a.Action == b.Action || !SameMenuChord(a, b)) {
                    continue;
                }

                issues.Add($"{Format(a)} is {a.Action} and {b.Action}");
            }
        }
    }

    private static void FindAcross(InputLayout game, MenuKeyLayout menu, List<string> issues) {
        foreach (var gameBind in game.Bindings) {
            if (string.IsNullOrEmpty(gameBind.Key) || gameBind.Hold || Math.Max(1, gameBind.Taps) != 1 || !FiresOnMenu(gameBind)) {
                continue;
            }

            foreach (var menuBind in menu.Bindings) {
                if (!KeyEquals(gameBind.Key, menuBind.Key)
                    || gameBind.Ctrl != menuBind.Ctrl
                    || gameBind.Shift != menuBind.Shift
                    || gameBind.Alt != menuBind.Alt) {
                    continue;
                }

                issues.Add($"{Format(menuBind)} is {gameBind.Action} and {menuBind.Action}");
            }
        }
    }

    private static bool SameKeyboardChord(InputBinding a, InputBinding b) {
        return KeyEquals(a.Key, b.Key)
               && a.Ctrl == b.Ctrl
               && a.Shift == b.Shift
               && a.Alt == b.Alt
               && a.Hold == b.Hold
               && Math.Max(1, a.Taps) == Math.Max(1, b.Taps);
    }

    private static bool SameMenuChord(MenuBinding a, MenuBinding b) {
        return KeyEquals(a.Key, b.Key) && a.Ctrl == b.Ctrl && a.Shift == b.Shift && a.Alt == b.Alt;
    }

    private static bool ContextsOverlap(InputBinding a, InputBinding b) {
        if (FiresEverywhere(a) || FiresEverywhere(b)) {
            return true;
        }

        return a.Contexts.Intersect(b.Contexts).Any();
    }

    private static bool FiresOnMenu(InputBinding binding) {
        return FiresEverywhere(binding) || binding.Contexts.Contains(InputContext.Menu);
    }

    private static bool FiresEverywhere(InputBinding binding) {
        return binding.Contexts.Count == 0 || binding.Contexts.Contains(InputContext.Always);
    }

    private static bool KeyEquals(string a, string b) {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static string Format(InputBinding binding) {
        return Format(binding.Key, binding.Ctrl, binding.Shift, binding.Alt);
    }

    private static string Format(MenuBinding binding) {
        return Format(binding.Key, binding.Ctrl, binding.Shift, binding.Alt);
    }

    private static string Format(string key, bool ctrl, bool shift, bool alt) {
        var chord = key;
        if (alt) {
            chord = "Alt+" + chord;
        }

        if (shift) {
            chord = "Shift+" + chord;
        }

        if (ctrl) {
            chord = "Ctrl+" + chord;
        }

        return chord;
    }
}
