using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.UI.Core;

namespace T1InvRec.Client.Input;

/// <summary>
///     MonoGame device poller over the GDD action map.
/// </summary>
public sealed class InputMap {
    private readonly InputMatcher _matcher;
    private int _previousWheel;

    public InputMap(InputLayout layout) {
        Layout = layout;
        Stack = new InputContextStack();
        _matcher = new InputMatcher(layout);
        _previousWheel = Mouse.GetState().ScrollWheelValue;
    }

    public InputLayout Layout { get; }

    public InputContextStack Stack { get; }

    public bool InvertScrollVertical { get; set; }

    public bool InvertScrollHorizontal { get; set; }

    public IReadOnlyList<InputEvent> Update(GameTime gameTime) {
        if (!InputListen.WindowActive) {
            var mouse = Mouse.GetState();
            _previousWheel = mouse.ScrollWheelValue;
            return _matcher.Poll(Stack, [], false, false, false, [], gameTime.TotalGameTime);
        }

        var keyboard = DeviceInput.Keyboard();
        var mouseActive = DeviceInput.Mouse();
        var keys = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var mouseDown = DeviceInput.MouseDown();
        var padDown = DeviceInput.PadsDown();
        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var events = _matcher.Poll(Stack, keys, ctrl, shift, alt, mouseDown, gameTime.TotalGameTime, padDown).ToList();
        var wheel = mouseActive.ScrollWheelValue;
        if (wheel != _previousWheel
            && (Stack.Top == InputContext.Gameplay
                || Stack.Top == InputContext.Text
                || Stack.Top == InputContext.Terminal)
            && ZoomUsesWheel()) {
            var delta = wheel - _previousWheel;
            if (InvertScrollVertical) {
                delta = -delta;
            }

            mouseDown.Add("Wheel");
            events.Add(_matcher.Zoom(delta));
        }

        _previousWheel = wheel;
        return events;
    }

    private bool ZoomUsesWheel() {
        return Layout.Bindings.Any(b =>
            b.Action == InputAction.Zoom
            && string.Equals(b.Mouse, "Wheel", StringComparison.OrdinalIgnoreCase)
            && (b.Contexts.Count == 0 || b.Contexts.Contains(InputContext.Gameplay)));
    }
}
