namespace T1InvRec.Data.Input;

/// <summary>Identity, display, and family (keyboard / mouse / pad) for one remappable chord.</summary>
public static class InputChord {
    public static bool IsEmpty(InputBinding binding) {
        return string.IsNullOrEmpty(binding.Key)
               && string.IsNullOrEmpty(binding.Mouse)
               && string.IsNullOrEmpty(binding.Pad);
    }

    public static string Id(InputBinding binding) {
        var key = JoinSorted(binding.Key);
        var mouse = JoinSorted(binding.Mouse);
        var pad = JoinSorted(binding.Pad);
        return $"{key}|{mouse}|{pad}|{binding.PadIndex}|{binding.Ctrl}|{binding.Shift}|{binding.Alt}|{binding.Hold}|{Math.Max(1, binding.Taps)}";
    }

    public static bool SameFamily(InputBinding a, InputBinding b) {
        return HasPad(a) == HasPad(b) && HasMouse(a) == HasMouse(b) && HasKey(a) == HasKey(b);
    }

    /// <summary>
    ///     True when two chords would fight over the same key, mouse button, or pad control
    ///     (hold vs tap of the same button counts). Modifiers and tap-count must match.
    /// </summary>
    public static bool Overlaps(InputBinding a, InputBinding b) {
        if (a.Ctrl != b.Ctrl || a.Shift != b.Shift || a.Alt != b.Alt) {
            return false;
        }

        if (Math.Max(1, a.Taps) != Math.Max(1, b.Taps)) {
            return false;
        }

        if (HasKey(a) && HasKey(b) && SameParts(a.Key, b.Key)) {
            return true;
        }

        if (HasMouse(a) && HasMouse(b) && SameParts(a.Mouse, b.Mouse)) {
            return true;
        }

        return HasPad(a) && HasPad(b) && SamePad(a, b);
    }

    public static bool HasKey(InputBinding binding) {
        return !string.IsNullOrEmpty(binding.Key);
    }

    public static bool HasMouse(InputBinding binding) {
        return !string.IsNullOrEmpty(binding.Mouse);
    }

    public static bool HasPad(InputBinding binding) {
        return !string.IsNullOrEmpty(binding.Pad);
    }

    public static void CopyChord(InputBinding from, InputBinding to) {
        to.Key = from.Key;
        to.Mouse = from.Mouse;
        to.Pad = from.Pad;
        to.PadIndex = from.PadIndex;
        to.Ctrl = from.Ctrl;
        to.Shift = from.Shift;
        to.Alt = from.Alt;
        to.Hold = from.Hold;
        to.Taps = Math.Max(1, from.Taps);
    }

    public static string Format(InputBinding binding, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        var parts = new List<string>();
        if (binding.Ctrl) {
            parts.Add(labels.Ctrl);
        }

        if (binding.Shift) {
            parts.Add(labels.Shift);
        }

        if (binding.Alt) {
            parts.Add(labels.Alt);
        }

        if (HasKey(binding)) {
            parts.Add(string.Join('+', PadTokens.Parts(binding.Key).Select(labels.Key)));
        }

        if (HasMouse(binding)) {
            var mouse = string.Join('+', PadTokens.Parts(binding.Mouse).Select(labels.Mouse));
            if (binding.Hold && !string.Equals(binding.Mouse, "Wheel", StringComparison.OrdinalIgnoreCase)) {
                mouse += "+" + labels.Drag;
            }

            parts.Add(mouse);
        }

        if (HasPad(binding)) {
            parts.Add(labels.Pad(binding.Pad, binding.PadIndex));
        }

        if (parts.Count == 0) {
            return "";
        }

        var chord = string.Join('+', parts);
        if (binding.Hold && !HasMouse(binding)) {
            chord += labels.HoldParen;
        }

        if (binding.Taps > 1) {
            chord += " ×" + binding.Taps;
        }

        return chord;
    }

    /// <summary>
    ///     Joins chords for one action. Consecutive numbered keys that only differ by index
    ///     (F1–F12, 1–9, NumPad1–NumPad9) collapse to a range instead of listing every bind.
    /// </summary>
    public static string FormatList(IEnumerable<InputBinding> bindings, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        var list = bindings.Where(b => !IsEmpty(b)).ToList();
        if (list.Count == 0) {
            return "—";
        }

        var used = new HashSet<InputBinding>();
        var parts = new List<string>();
        foreach (var binding in list) {
            if (!used.Add(binding)) {
                continue;
            }

            if (!TryNumberedKey(binding, out var prefix, out _) || HasMouse(binding) || HasPad(binding)) {
                parts.Add(Format(binding, labels));
                continue;
            }

            var family = list
                .Where(b => ReferenceEquals(b, binding) || (!used.Contains(b) && SameNumberedFamily(binding, b, prefix)))
                .Select(b => (Binding: b, Number: NumberedValue(b.Key)))
                .OrderBy(item => item.Number)
                .ToList();
            foreach (var run in ConsecutiveRuns(family)) {
                foreach (var item in run) {
                    used.Add(item.Binding);
                }

                if (run.Count >= 3) {
                    parts.Add(FormatRun(run[0].Binding, run[^1].Binding, labels));
                } else {
                    foreach (var item in run) {
                        parts.Add(Format(item.Binding, labels));
                    }
                }
            }
        }

        return JoinAlternates(parts);
    }

    public const string AlternateSeparator = " | ";

    public static string JoinAlternates(IEnumerable<string> chords) {
        var parts = chords
            .Where(c => !string.IsNullOrWhiteSpace(c) && c != "—")
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return parts.Count == 0 ? "—" : string.Join(AlternateSeparator, parts);
    }

    public static string Format(MenuBinding binding, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        var parts = new List<string>();
        if (binding.Ctrl) {
            parts.Add(labels.Ctrl);
        }

        if (binding.Shift) {
            parts.Add(labels.Shift);
        }

        if (binding.Alt) {
            parts.Add(labels.Alt);
        }

        if (!string.IsNullOrEmpty(binding.Key)) {
            parts.Add(labels.Key(binding.Key));
        }

        return parts.Count == 0 ? "" : string.Join('+', parts);
    }

    public static string FormatList(IEnumerable<MenuBinding> bindings, InputLabels? labels = null) {
        labels ??= InputLabels.English;
        return JoinAlternates(bindings.Select(b => Format(b, labels)));
    }

    public static string PrettyKey(string key, InputLabels? labels = null) {
        return (labels ?? InputLabels.English).Key(key);
    }

    public static string PrettyMouse(string mouse, InputLabels? labels = null) {
        return (labels ?? InputLabels.English).Mouse(mouse);
    }

    private static string JoinSorted(string chord) {
        var parts = PadTokens.Parts(chord);
        if (parts.Count == 0) {
            return "";
        }

        return string.Join('+', parts.OrderBy(p => p, StringComparer.OrdinalIgnoreCase));
    }

    private static bool SameParts(string a, string b) {
        return string.Equals(JoinSorted(a), JoinSorted(b), StringComparison.OrdinalIgnoreCase);
    }

    private static bool SamePad(InputBinding a, InputBinding b) {
        if (!SameParts(a.Pad, b.Pad)) {
            return false;
        }

        return a.PadIndex < 0 || b.PadIndex < 0 || a.PadIndex == b.PadIndex;
    }

    private static bool TryNumberedKey(InputBinding binding, out string prefix, out int number) {
        prefix = "";
        number = 0;
        return HasKey(binding) && TrySplitNumbered(binding.Key, out prefix, out number);
    }

    private static bool SameNumberedFamily(InputBinding a, InputBinding b, string prefix) {
        if (!TryNumberedKey(b, out var other, out _) || HasMouse(b) || HasPad(b)) {
            return false;
        }

        return string.Equals(prefix, other, StringComparison.OrdinalIgnoreCase)
               && a.Ctrl == b.Ctrl
               && a.Shift == b.Shift
               && a.Alt == b.Alt
               && a.Hold == b.Hold
               && Math.Max(1, a.Taps) == Math.Max(1, b.Taps);
    }

    private static bool TrySplitNumbered(string key, out string prefix, out int number) {
        prefix = "";
        number = 0;
        if (string.IsNullOrEmpty(key)) {
            return false;
        }

        var i = key.Length - 1;
        while (i >= 0 && char.IsDigit(key[i])) {
            i--;
        }

        if (i == key.Length - 1) {
            return false;
        }

        if (!int.TryParse(key[(i + 1)..], out number)) {
            return false;
        }

        prefix = i >= 0 ? key[..(i + 1)] : "";
        return true;
    }

    private static int NumberedValue(string key) {
        return TrySplitNumbered(key, out _, out var number) ? number : 0;
    }

    private static List<List<(InputBinding Binding, int Number)>> ConsecutiveRuns(
        List<(InputBinding Binding, int Number)> family) {
        var runs = new List<List<(InputBinding Binding, int Number)>>();
        if (family.Count == 0) {
            return runs;
        }

        var current = new List<(InputBinding Binding, int Number)> { family[0] };
        for (var i = 1; i < family.Count; i++) {
            if (family[i].Number == current[^1].Number + 1) {
                current.Add(family[i]);
            } else {
                runs.Add(current);
                current = [family[i]];
            }
        }

        runs.Add(current);
        return runs;
    }

    private static string FormatRun(InputBinding first, InputBinding last, InputLabels labels) {
        var extra = "";
        if (first.Hold && !HasMouse(first)) {
            extra += labels.HoldParen;
        }

        if (first.Taps > 1) {
            extra += " ×" + first.Taps;
        }

        var head = Format(first, labels);
        if (extra.Length > 0 && head.EndsWith(extra, StringComparison.Ordinal)) {
            head = head[..^extra.Length];
        }

        return head + " ... " + labels.Key(last.Key) + extra;
    }
}
