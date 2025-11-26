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

    public IReadOnlyList<InputEvent> Update(GameTime gameTime) {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var keys = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var mouseDown = new List<string>();
        if (mouse.LeftButton == ButtonState.Pressed) {
            mouseDown.Add("Left");
        }

        if (mouse.RightButton == ButtonState.Pressed) {
            mouseDown.Add("Right");
        }

        if (mouse.MiddleButton == ButtonState.Pressed) {
            mouseDown.Add("Middle");
        }

        var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
        var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
        var events = _matcher.Poll(Stack, keys, ctrl, shift, alt, mouseDown, gameTime.TotalGameTime).ToList();
        var wheel = mouse.ScrollWheelValue;
        if (wheel != _previousWheel && Stack.Top == InputContext.Gameplay) {
            events.Add(_matcher.Zoom(wheel - _previousWheel));
        }

        _previousWheel = wheel;
        return events;
    }
}
