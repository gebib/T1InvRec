using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;

namespace T1InvRec.UI.Core;

/// <summary>
///     Keyboard and mouse snapshots. When the game is not the active window, keys and buttons
///     are empty so background typing cannot reach the UI.
/// </summary>
public static class DeviceInput {
    private static int _x;
    private static int _y;
    private static int _wheel;
    private static int _horizontalWheel;

    public static KeyboardState Keyboard() {
        return InputListen.WindowActive ? Microsoft.Xna.Framework.Input.Keyboard.GetState() : default;
    }

    public static MouseState Mouse() {
        var real = Microsoft.Xna.Framework.Input.Mouse.GetState();
        if (!InputListen.WindowActive) {
            return new MouseState(
                _x,
                _y,
                _wheel,
                ButtonState.Released,
                ButtonState.Released,
                ButtonState.Released,
                ButtonState.Released,
                ButtonState.Released,
                _horizontalWheel);
        }

        _x = real.X;
        _y = real.Y;
        _wheel = real.ScrollWheelValue;
        _horizontalWheel = real.HorizontalScrollWheelValue;
        return real;
    }
}
