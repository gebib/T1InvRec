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
}
