namespace T1InvRec.Data.Input;

/// <summary>
///     Matches a layout against a device snapshot. Used by tests (fake snapshot) and Client (MonoGame).
/// </summary>
public sealed class InputMatcher {
    private readonly InputLayout _layout;
    private readonly InputTapTracker _taps = new();
    private readonly HashSet<string> _prevKeys = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _prevMouse = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _prevChords = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HoldRepeat> _repeats = new(StringComparer.Ordinal);
    private TimeSpan _lastPoll;
    private bool _pollPrimed;

    public InputMatcher(InputLayout layout) {
        _layout = layout;
    }

    public IReadOnlyList<InputEvent> Poll(
        InputContextStack stack,
        IReadOnlyCollection<string> keysDown,
        bool ctrl,
        bool shift,
        bool alt,
        IReadOnlyCollection<string> mouseDown,
        TimeSpan totalTime,
        IReadOnlyCollection<string>? padDown = null) {
        var events = new List<InputEvent>();
        var keySet = new HashSet<string>(keysDown, StringComparer.OrdinalIgnoreCase);
        var mouseSet = new HashSet<string>(mouseDown, StringComparer.OrdinalIgnoreCase);
        var padSet = new HashSet<string>(padDown ?? [], StringComparer.OrdinalIgnoreCase);
        var tapsThisFrame = new Dictionary<string, int>(StringComparer.Ordinal);
        var dt = 0f;
        if (_pollPrimed) {
            dt = (float)Math.Clamp((totalTime - _lastPoll).TotalSeconds, 0, 0.25);
        }

        _pollPrimed = true;
        _lastPoll = totalTime;
        var nextChords = new HashSet<string>(StringComparer.Ordinal);

        foreach (var binding in _layout.Bindings) {
            if (!stack.Matches(binding) || InputChord.IsEmpty(binding)) {
                continue;
            }

            if (binding.Ctrl != ctrl || binding.Shift != shift || binding.Alt != alt) {
                continue;
            }

            if (!ChordDown(binding, keySet, mouseSet, padSet)) {
                continue;
            }

            var id = InputChord.Id(binding);
            var wasDown = _prevChords.Contains(id);
            AddIfEdge(events, binding, down: true, wasDown, totalTime, id, tapsThisFrame);
            AddIfRepeat(events, binding, down: true, stack, id, dt);
            nextChords.Add(id);
        }

        foreach (var id in _prevChords) {
            if (nextChords.Contains(id)) {
                continue;
            }

            var binding = _layout.Bindings.FirstOrDefault(b => InputChord.Id(b) == id);
            if (binding is null || binding.Hold || !stack.Matches(binding)) {
                continue;
            }

            events.Add(new InputEvent { Action = binding.Action, Kind = InputEventKind.Released, Slot = binding.Slot });
        }

        _prevChords.Clear();
        foreach (var id in nextChords) {
            _prevChords.Add(id);
        }

        _prevKeys.Clear();
        foreach (var key in keySet) {
            _prevKeys.Add(key);
        }

        _prevMouse.Clear();
        foreach (var button in mouseSet) {
            _prevMouse.Add(button);
        }

        return events;
    }

    private static bool ChordDown(
        InputBinding binding,
        HashSet<string> keys,
        HashSet<string> mouse,
        HashSet<string> pad) {
        if (InputChord.HasKey(binding) && !AllPartsDown(binding.Key, keys)) {
            return false;
        }

        if (InputChord.HasMouse(binding) && !MouseDown(binding.Mouse, mouse)) {
            return false;
        }

        if (InputChord.HasPad(binding) && !PadTokens.AllDown(binding.Pad, binding.PadIndex, pad)) {
            return false;
        }

        return true;
    }

    private static bool AllPartsDown(string chord, HashSet<string> down) {
        foreach (var part in PadTokens.Parts(chord)) {
            if (!down.Contains(part)) {
                return false;
            }
        }

        return PadTokens.Parts(chord).Count > 0;
    }

    private static bool MouseDown(string mouse, HashSet<string> down) {
        foreach (var part in PadTokens.Parts(mouse)) {
            if (part.Equals("Wheel", StringComparison.OrdinalIgnoreCase)) {
                if (!down.Contains("Wheel") && !down.Contains("WheelUp") && !down.Contains("WheelDown")) {
                    return false;
                }

                continue;
            }

            if (!down.Contains(part)) {
                return false;
            }
        }

        return PadTokens.Parts(mouse).Count > 0;
    }

    public InputEvent Zoom(int wheelDelta) {
        return new InputEvent {
            Action = InputAction.Zoom,
            Kind = wheelDelta > 0 ? InputEventKind.Pressed : InputEventKind.Released,
            Slot = wheelDelta
        };
    }

    private void AddIfEdge(
        List<InputEvent> events,
        InputBinding binding,
        bool down,
        bool wasDown,
        TimeSpan now,
        string keyId,
        Dictionary<string, int> tapsThisFrame) {
        if (binding.Hold) {
            if (down) {
                events.Add(new InputEvent { Action = binding.Action, Kind = InputEventKind.Held, Slot = binding.Slot });
            }

            return;
        }

        if (down && !wasDown) {
            if (!tapsThisFrame.TryGetValue(keyId, out var taps)) {
                taps = _taps.Register(keyId, now);
                tapsThisFrame[keyId] = taps;
            }

            if (taps == Math.Max(1, binding.Taps)) {
                events.Add(new InputEvent { Action = binding.Action, Kind = InputEventKind.Pressed, Slot = binding.Slot });
            }
        } else if (!down && wasDown) {
            events.Add(new InputEvent { Action = binding.Action, Kind = InputEventKind.Released, Slot = binding.Slot });
        }
    }

    private void AddIfRepeat(
        List<InputEvent> events,
        InputBinding binding,
        bool down,
        InputContextStack stack,
        string keyId,
        float dt) {
        if (!down || binding.Hold || !RepeatsWhileHeld(binding.Action, stack.Top)) {
            if (_repeats.TryGetValue(keyId, out var idle)) {
                idle.Reset();
            }

            return;
        }

        if (!_repeats.TryGetValue(keyId, out var repeat)) {
            repeat = new HoldRepeat();
            _repeats[keyId] = repeat;
        }

        var extra = repeat.Extra(true, dt, maxBurst: 8);
        for (var i = 0; i < extra; i++) {
            events.Add(new InputEvent { Action = binding.Action, Kind = InputEventKind.Pressed, Slot = binding.Slot });
        }
    }

    private static bool RepeatsWhileHeld(InputAction action, InputContext top) {
        if (top is not InputContext.Menu and not InputContext.Pause) {
            return false;
        }

        return action is InputAction.PauseOrBack or InputAction.MenuForward;
    }
}
