namespace T1InvRec.Data.Input;

public enum BindCaptureStatus {
    Waiting,
    Captured,
    Cancelled
}

/// <summary>
///     Listens for the next keyboard, mouse, wheel, or gamepad chord after all buttons are released
///     (so the click that opened capture is not recorded). Keys complete on press; mouse and pad
///     complete on release so a short click vs hold/drag can be told apart.
/// </summary>
public sealed class BindCapture {
    private bool _waitingRelease = true;
    private bool _tracking;
    private float _held;
    private InputBinding _draft = new();
    private HashSet<string> _trackKeys = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _trackMouse = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _trackPad = new(StringComparer.OrdinalIgnoreCase);

    public void Begin() {
        _waitingRelease = true;
        _tracking = false;
        _held = 0;
        _draft = new InputBinding();
        _trackKeys.Clear();
        _trackMouse.Clear();
        _trackPad.Clear();
    }

    public BindCaptureStatus Poll(
        IReadOnlyCollection<string> keys,
        IReadOnlyCollection<string> previousKeys,
        IReadOnlyCollection<string> mouse,
        IReadOnlyCollection<string> previousMouse,
        IReadOnlyCollection<string> pad,
        IReadOnlyCollection<string> previousPad,
        bool ctrl,
        bool shift,
        bool alt,
        int wheelDelta,
        float dt,
        out InputBinding chord) {
        chord = new InputBinding();
        var keySet = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        if (Edge("Escape", previousKeys, keySet) || Edge("Tab", previousKeys, keySet)) {
            Begin();
            return BindCaptureStatus.Cancelled;
        }

        var idle = Primaries(keySet).Count == 0 && mouse.Count == 0 && pad.Count == 0 && wheelDelta == 0;
        if (_waitingRelease) {
            if (idle) {
                _waitingRelease = false;
            }

            return BindCaptureStatus.Waiting;
        }

        if (_tracking) {
            Absorb(keySet, mouse, pad, ctrl, shift, alt);
            _held += Math.Max(0f, dt);
            var mouseUp = _trackMouse.Count > 0 && mouse.Count == 0;
            var padUp = _trackPad.Count > 0 && !StillHoldingPad(pad);
            var keyUp = _trackKeys.Count > 0 && Primaries(keySet).Count == 0;
            if (mouseUp || padUp || keyUp) {
                chord = Finish(hold: _held >= 0.18f || HasAnalog(_draft.Pad));
                return BindCaptureStatus.Captured;
            }

            return BindCaptureStatus.Waiting;
        }

        var newKeys = Primaries(keySet).Where(k => !Contains(previousKeys, k)).ToList();
        var newMouse = mouse.Where(m => !Contains(previousMouse, m)).ToList();
        var newPad = pad.Where(p => !Contains(previousPad, p)).ToList();
        if (wheelDelta != 0 && newKeys.Count == 0 && newMouse.Count == 0 && newPad.Count == 0) {
            chord = new InputBinding { Mouse = "Wheel" };
            return BindCaptureStatus.Captured;
        }

        if (newKeys.Count == 0 && newMouse.Count == 0 && newPad.Count == 0) {
            return BindCaptureStatus.Waiting;
        }

        _tracking = true;
        _held = 0;
        Absorb(keySet, mouse, pad, ctrl, shift, alt);
        if (newMouse.Count == 0 && !HasAnalog(_draft.Pad)
            && (_trackKeys.Count > 0 || _trackPad.Any(t => !IsAnalogOnly(PadTokens.NameOf(t))))) {
            chord = Finish(hold: false);
            return BindCaptureStatus.Captured;
        }

        return BindCaptureStatus.Waiting;
    }

    private void Absorb(
        HashSet<string> keys,
        IReadOnlyCollection<string> mouse,
        IReadOnlyCollection<string> pad,
        bool ctrl,
        bool shift,
        bool alt) {
        _draft.Ctrl = ctrl;
        _draft.Shift = shift;
        _draft.Alt = alt;
        foreach (var key in Primaries(keys)) {
            _trackKeys.Add(key);
        }

        foreach (var button in mouse) {
            if (!button.StartsWith("Wheel", StringComparison.OrdinalIgnoreCase)) {
                _trackMouse.Add(button);
            }
        }

        foreach (var token in pad) {
            _trackPad.Add(token);
        }

        CollapseStickDirections(_trackPad);
        _draft.Key = PadTokens.Join(_trackKeys);
        _draft.Mouse = PadTokens.Join(_trackMouse);
        if (_trackPad.Count > 0) {
            _draft.PadIndex = PadTokens.IndexOf(_trackPad.First());
            _draft.Pad = PadTokens.Join(_trackPad
                .Where(t => _draft.PadIndex < 0 || PadTokens.IndexOf(t) == _draft.PadIndex)
                .Select(PadTokens.NameOf));
        }
    }

    private InputBinding Finish(bool hold) {
        var chord = new InputBinding();
        InputChord.CopyChord(_draft, chord);
        chord.Hold = hold && !string.Equals(chord.Mouse, "Wheel", StringComparison.OrdinalIgnoreCase);
        chord.Taps = 1;
        Begin();
        return chord;
    }

    private bool StillHoldingPad(IReadOnlyCollection<string> pad) {
        var digital = _trackPad.Where(t => !IsAnalogOnly(PadTokens.NameOf(t))).ToList();
        if (digital.Count > 0) {
            return digital.Any(t => Contains(pad, t));
        }

        foreach (var token in _trackPad) {
            if (Contains(pad, token)) {
                return true;
            }
        }

        return false;
    }

    private static bool HasAnalog(string pad) {
        return PadTokens.Parts(pad).Any(IsAnalogOnly);
    }

    private static bool IsAnalogOnly(string name) {
        if (name.StartsWith("JoyAxis", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Trigger", StringComparison.OrdinalIgnoreCase)) {
            return true;
        }

        return name is "LeftStick" or "RightStick" or "LeftStickLeft" or "LeftStickRight" or "LeftStickUp"
            or "LeftStickDown" or "RightStickLeft" or "RightStickRight" or "RightStickUp" or "RightStickDown";
    }

    private static void CollapseStickDirections(HashSet<string> pad) {
        foreach (var token in pad.ToList()) {
            var name = PadTokens.NameOf(token);
            if (name is not ("LeftStick" or "RightStick")) {
                continue;
            }

            var prefix = token[..^name.Length];
            foreach (var dir in new[] { "Left", "Right", "Up", "Down" }) {
                pad.Remove(prefix + name + dir);
            }
        }
    }

    private static List<string> Primaries(HashSet<string> keys) {
        return keys.Where(k => !IsModifier(k)).ToList();
    }

    private static bool IsModifier(string key) {
        return key is "LeftShift" or "RightShift" or "LeftControl" or "RightControl"
            or "LeftAlt" or "RightAlt" or "LeftWindows" or "RightWindows";
    }

    private static bool Edge(string name, IReadOnlyCollection<string> previous, HashSet<string> now) {
        return now.Contains(name) && !Contains(previous, name);
    }

    private static bool Contains(IReadOnlyCollection<string> set, string value) {
        foreach (var item in set) {
            if (string.Equals(item, value, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
        }

        return false;
    }
}
