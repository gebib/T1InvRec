using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;

namespace T1InvRec.UI.Core;

/// <summary>
///     Keyboard, mouse, and gamepad snapshots. When the game is not the active window, keys and buttons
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

    public static List<string> MouseDown() {
        var mouse = Mouse();
        var down = new List<string>();
        if (mouse.LeftButton == ButtonState.Pressed) {
            down.Add("Left");
        }

        if (mouse.RightButton == ButtonState.Pressed) {
            down.Add("Right");
        }

        if (mouse.MiddleButton == ButtonState.Pressed) {
            down.Add("Middle");
        }

        if (mouse.XButton1 == ButtonState.Pressed) {
            down.Add("XButton1");
        }

        if (mouse.XButton2 == ButtonState.Pressed) {
            down.Add("XButton2");
        }

        return down;
    }

    public static List<string> PadsDown() {
        var tokens = new List<string>();
        if (!InputListen.WindowActive) {
            return tokens;
        }

        var padCount = Math.Max(4, GamePad.MaximumGamePadCount);
        for (var i = 0; i < padCount; i++) {
            AppendPad(GamePad.GetState(i), i, tokens);
        }

        if (Joystick.IsSupported) {
            var joyCount = Math.Max(0, Joystick.LastConnectedIndex + 1);
            for (var i = 0; i < joyCount; i++) {
                var caps = Joystick.GetCapabilities(i);
                if (!caps.IsConnected || caps.IsGamepad) {
                    continue;
                }

                AppendJoystick(Joystick.GetState(i), i, tokens);
            }
        }

        return tokens;
    }

    public static void AppendPad(GamePadState state, int index, List<string> tokens) {
        if (!state.IsConnected) {
            return;
        }

        var prefix = index + ":";
        var b = state.Buttons;
        if (b.A == ButtonState.Pressed) {
            tokens.Add(prefix + "A");
        }

        if (b.B == ButtonState.Pressed) {
            tokens.Add(prefix + "B");
        }

        if (b.X == ButtonState.Pressed) {
            tokens.Add(prefix + "X");
        }

        if (b.Y == ButtonState.Pressed) {
            tokens.Add(prefix + "Y");
        }

        if (b.Start == ButtonState.Pressed) {
            tokens.Add(prefix + "Start");
        }

        if (b.Back == ButtonState.Pressed) {
            tokens.Add(prefix + "Back");
        }

        if (b.BigButton == ButtonState.Pressed) {
            tokens.Add(prefix + "BigButton");
        }

        if (b.LeftShoulder == ButtonState.Pressed) {
            tokens.Add(prefix + "LeftShoulder");
        }

        if (b.RightShoulder == ButtonState.Pressed) {
            tokens.Add(prefix + "RightShoulder");
        }

        if (b.LeftStick == ButtonState.Pressed) {
            tokens.Add(prefix + "LeftStickPress");
        }

        if (b.RightStick == ButtonState.Pressed) {
            tokens.Add(prefix + "RightStickPress");
        }

        var d = state.DPad;
        if (d.Up == ButtonState.Pressed) {
            tokens.Add(prefix + "DPadUp");
        }

        if (d.Down == ButtonState.Pressed) {
            tokens.Add(prefix + "DPadDown");
        }

        if (d.Left == ButtonState.Pressed) {
            tokens.Add(prefix + "DPadLeft");
        }

        if (d.Right == ButtonState.Pressed) {
            tokens.Add(prefix + "DPadRight");
        }

        if (state.Triggers.Left >= PadTokens.TriggerDown) {
            tokens.Add(prefix + "LeftTrigger");
        }

        if (state.Triggers.Right >= PadTokens.TriggerDown) {
            tokens.Add(prefix + "RightTrigger");
        }

        AppendStick(prefix, "LeftStick", state.ThumbSticks.Left, tokens);
        AppendStick(prefix, "RightStick", state.ThumbSticks.Right, tokens);
    }

    private static void AppendStick(string prefix, string name, Vector2 stick, List<string> tokens) {
        if (stick.Length() >= PadTokens.StickDead) {
            tokens.Add(prefix + name);
        }

        if (stick.X <= -PadTokens.StickDead) {
            tokens.Add(prefix + name + "Left");
        }

        if (stick.X >= PadTokens.StickDead) {
            tokens.Add(prefix + name + "Right");
        }

        if (stick.Y <= -PadTokens.StickDead) {
            tokens.Add(prefix + name + "Down");
        }

        if (stick.Y >= PadTokens.StickDead) {
            tokens.Add(prefix + name + "Up");
        }
    }

    private static void AppendJoystick(JoystickState state, int index, List<string> tokens) {
        if (!state.IsConnected) {
            return;
        }

        var prefix = index + ":";
        var buttons = state.Buttons;
        var limit = Math.Min(buttons.Length, 32);
        for (var i = 0; i < limit; i++) {
            if (buttons[i] == ButtonState.Pressed) {
                tokens.Add(prefix + "JoyButton" + i);
            }
        }

        var axes = state.Axes;
        var axisLimit = Math.Min(axes.Length, 8);
        var dead = (int)(32767 * PadTokens.StickDead);
        for (var i = 0; i < axisLimit; i++) {
            if (axes[i] >= dead) {
                tokens.Add(prefix + "JoyAxis" + i + "+");
            } else if (axes[i] <= -dead) {
                tokens.Add(prefix + "JoyAxis" + i + "-");
            }
        }

        var hats = state.Hats;
        var hatLimit = Math.Min(hats.Length, 4);
        for (var i = 0; i < hatLimit; i++) {
            var hat = hats[i];
            if (hat.Up == ButtonState.Pressed) {
                tokens.Add(prefix + "JoyHat" + i + "Up");
            }

            if (hat.Down == ButtonState.Pressed) {
                tokens.Add(prefix + "JoyHat" + i + "Down");
            }

            if (hat.Left == ButtonState.Pressed) {
                tokens.Add(prefix + "JoyHat" + i + "Left");
            }

            if (hat.Right == ButtonState.Pressed) {
                tokens.Add(prefix + "JoyHat" + i + "Right");
            }
        }
    }
}
