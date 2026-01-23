using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;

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

        var keyboard = Keyboard.GetState();
        var mouseActive = Mouse.GetState();
        var keys = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var mouseDown = new List<string>();
        if (mouseActive.LeftButton == ButtonState.Pressed) {
            mouseDown.Add("Left");
        }

        if (mouseActive.RightButton == ButtonState.Pressed) {
            mouseDown.Add("Right");
        }

        if (mouseActive.MiddleButton == ButtonState.Pressed) {
            mouseDown.Add("Middle");
        }

        if (mouseActive.XButton1 == ButtonState.Pressed) {
            mouseDown.Add("XButton1");
        }

        if (mouseActive.XButton2 == ButtonState.Pressed) {
            mouseDown.Add("XButton2");
        }

        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var events = _matcher.Poll(Stack, keys, ctrl, shift, alt, mouseDown, gameTime.TotalGameTime).ToList();
        var wheel = mouseActive.ScrollWheelValue;
        if (wheel != _previousWheel && Stack.Top == InputContext.Gameplay) {
            var delta = wheel - _previousWheel;
            if (InvertScrollVertical) {
                delta = -delta;
            }

            events.Add(_matcher.Zoom(delta));
        }

        _previousWheel = wheel;
        return events;
    }
}
