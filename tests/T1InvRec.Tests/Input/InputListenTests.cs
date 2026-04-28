using T1InvRec.Data.Input;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.Input;

public sealed class InputListenTests {
    [Fact]
    public void DeviceInput_KeyboardIsEmptyWhenWindowInactive() {
        var previous = InputListen.WindowActive;
        try {
            InputListen.WindowActive = false;
            Assert.Empty(DeviceInput.Keyboard().GetPressedKeys());
        } finally {
            InputListen.WindowActive = previous;
        }
    }

    [Fact]
    public void DeviceInput_MouseButtonsReleasedWhenWindowInactive() {
        var previous = InputListen.WindowActive;
        try {
            InputListen.WindowActive = false;
            var mouse = DeviceInput.Mouse();
            Assert.Equal(Microsoft.Xna.Framework.Input.ButtonState.Released, mouse.LeftButton);
            Assert.Equal(Microsoft.Xna.Framework.Input.ButtonState.Released, mouse.RightButton);
            Assert.Equal(Microsoft.Xna.Framework.Input.ButtonState.Released, mouse.MiddleButton);
        } finally {
            InputListen.WindowActive = previous;
        }
    }
}
