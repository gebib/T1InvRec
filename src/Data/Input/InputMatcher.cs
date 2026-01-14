namespace T1InvRec.Data.Input;

/// <summary>
///     Matches a layout against a device snapshot. Used by tests (fake snapshot) and Client (MonoGame).
/// </summary>
public sealed class InputMatcher {
    private readonly InputLayout _layout;
    private readonly InputTapTracker _taps = new();
    private readonly HashSet<string> _prevKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _prevMouse = new(StringComparer.Ordinal);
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
        TimeSpan totalTime) {
        var events = new List<InputEvent>();
        var keySet = new HashSet<string>(keysDown, StringComparer.Ordinal);
        var mouseSet = new HashSet<string>(mouseDown, StringComparer.Ordinal);
        var tapsThisFrame = new Dictionary<string, int>(StringComparer.Ordinal);
        var dt = 0f;
        if (_pollPrimed) {
            dt = (float)Math.Clamp((totalTime - _lastPoll).TotalSeconds, 0, 0.25);
        }

        _pollPrimed = true;
        _lastPoll = totalTime;

        foreach (var binding in _layout.Bindings) {
            if (!stack.Matches(binding)) {
                continue;
            }

            if (binding.Ctrl != ctrl || binding.Shift != shift || binding.Alt != alt) {
                continue;
            }

            if (!string.IsNullOrEmpty(binding.Key)) {
                var down = keySet.Contains(binding.Key);
                var wasDown = _prevKeys.Contains(binding.Key);
                AddIfEdge(events, binding, down, wasDown, totalTime, keyId: binding.Key + ModTag(binding), tapsThisFrame);
                AddIfRepeat(events, binding, down, stack, keyId: binding.Key + ModTag(binding), dt);
                continue;
            }

            if (!string.IsNullOrEmpty(binding.Mouse)) {
                if (binding.Mouse.Equals("Wheel", StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var down = mouseSet.Contains(binding.Mouse);
                var wasDown = _prevMouse.Contains(binding.Mouse);
                AddIfEdge(events, binding, down, wasDown, totalTime, keyId: "mouse:" + binding.Mouse + ModTag(binding), tapsThisFrame);
                AddIfRepeat(events, binding, down, stack, keyId: "mouse:" + binding.Mouse + ModTag(binding), dt);
            }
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

    private static string ModTag(InputBinding binding) {
        return (binding.Ctrl ? "+c" : "") + (binding.Shift ? "+s" : "") + (binding.Alt ? "+a" : "");
    }
}
