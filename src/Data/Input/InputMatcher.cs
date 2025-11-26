namespace T1InvRec.Data.Input;

/// <summary>
///     Matches a layout against a device snapshot. Used by tests (fake snapshot) and Client (MonoGame).
/// </summary>
public sealed class InputMatcher {
    private readonly InputLayout _layout;
    private readonly InputTapTracker _taps = new();
    private readonly HashSet<string> _prevKeys = new(StringComparer.Ordinal);
    private readonly HashSet<string> _prevMouse = new(StringComparer.Ordinal);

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
                continue;
            }

            if (!string.IsNullOrEmpty(binding.Mouse)) {
                if (binding.Mouse.Equals("Wheel", StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var down = mouseSet.Contains(binding.Mouse);
                var wasDown = _prevMouse.Contains(binding.Mouse);
                AddIfEdge(events, binding, down, wasDown, totalTime, keyId: "mouse:" + binding.Mouse + ModTag(binding), tapsThisFrame);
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

    private static string ModTag(InputBinding binding) {
        return (binding.Ctrl ? "+c" : "") + (binding.Shift ? "+s" : "") + (binding.Alt ? "+a" : "");
    }
}
