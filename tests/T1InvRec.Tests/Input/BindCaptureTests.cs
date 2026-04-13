using T1InvRec.Data.Input;

namespace T1InvRec.Tests.Input;

public sealed class BindCaptureTests {
    [Fact]
    public void IgnoresTheClickThatOpenedCapture() {
        var capture = new BindCapture();
        capture.Begin();
        Assert.Equal(BindCaptureStatus.Waiting, Poll(capture, mouse: ["Left"], prevMouse: []));
        Assert.Equal(BindCaptureStatus.Waiting, Poll(capture, mouse: []));
        Assert.Equal(BindCaptureStatus.Waiting, Poll(capture, mouse: ["Left"], prevMouse: []));
        Assert.Equal(BindCaptureStatus.Captured, Poll(capture, mouse: [], prevMouse: ["Left"], dt: 0.05f));
    }

    [Fact]
    public void KeyboardCompletesOnPress() {
        var capture = new BindCapture();
        capture.Begin();
        Poll(capture);
        Assert.Equal(BindCaptureStatus.Captured, Poll(capture, keys: ["S"], prevKeys: []));
    }

    [Fact]
    public void PadStickPlusClick_IsOneChord() {
        var capture = new BindCapture();
        capture.Begin();
        Poll(capture);
        Assert.Equal(BindCaptureStatus.Waiting, Poll(capture, pad: ["0:RightStick", "0:RightStickPress"], prevPad: []));
        var status = Poll(capture, out var chord, pad: ["0:RightStick"], prevPad: ["0:RightStick", "0:RightStickPress"], dt: 0.2f);
        Assert.Equal(BindCaptureStatus.Captured, status);
        Assert.Contains("RightStick", chord.Pad);
        Assert.Contains("RightStickPress", chord.Pad);
        Assert.Equal(0, chord.PadIndex);
        Assert.True(chord.Hold);
    }

    [Fact]
    public void Matcher_PadChordFires() {
        var layout = new InputLayout();
        layout.Bindings.Add(new InputBinding {
            Action = InputAction.BoxSelect,
            Pad = "RightStick+RightStickPress",
            PadIndex = 0,
            Hold = true,
            Contexts = [InputContext.Gameplay]
        });
        var matcher = new InputMatcher(layout);
        var stack = new InputContextStack();
        stack.SetBase(InputContext.Gameplay);
        matcher.Poll(stack, [], false, false, false, [], TimeSpan.Zero, []);
        var held = matcher.Poll(
            stack,
            [],
            false,
            false,
            false,
            [],
            TimeSpan.FromMilliseconds(16),
            ["0:RightStick", "0:RightStickPress"]);
        Assert.Contains(held, e => e.Action == InputAction.BoxSelect && e.Kind == InputEventKind.Held);
    }

    [Fact]
    public void ChordFormat_ShowsPadAndMouse() {
        Assert.Equal("LMB+Drag", InputChord.Format(new InputBinding { Mouse = "Left", Hold = true }));
        Assert.Equal("P1 Right Stick + RS Click", InputChord.Format(new InputBinding {
            Pad = "RightStick+RightStickPress",
            PadIndex = 0
        }));
    }

    [Fact]
    public void PadStickThenClick_WaitsForClick() {
        var capture = new BindCapture();
        capture.Begin();
        Poll(capture);
        Assert.Equal(
            BindCaptureStatus.Waiting,
            Poll(capture, pad: ["0:RightStick", "0:RightStickRight"], prevPad: []));
        Assert.Equal(
            BindCaptureStatus.Waiting,
            Poll(capture, pad: ["0:RightStick", "0:RightStickRight", "0:RightStickPress"], prevPad: ["0:RightStick", "0:RightStickRight"]));
        var status = Poll(
            capture,
            out var chord,
            pad: ["0:RightStick", "0:RightStickRight"],
            prevPad: ["0:RightStick", "0:RightStickRight", "0:RightStickPress"],
            dt: 0.2f);
        Assert.Equal(BindCaptureStatus.Captured, status);
        Assert.Equal("RightStick+RightStickPress", chord.Pad);
        Assert.DoesNotContain("RightStickRight", chord.Pad);
        Assert.True(chord.Hold);
    }

    [Fact]
    public void ApplyCapture_ReplacesMouseWithPad() {
        var layout = DefaultInputLayout.Create();
        var captured = new InputBinding { Pad = "RightStick+RightStickPress", PadIndex = 0, Hold = true };
        GameplayBinds.ApplyCapture(layout, InputAction.BoxSelect, captured);
        Assert.DoesNotContain(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Mouse == "Left");
        Assert.Contains(layout.Bindings, b => b.Action == InputAction.BoxSelect && b.Pad == "RightStick+RightStickPress");
        Assert.Single(GameplayBinds.For(layout, InputAction.BoxSelect));
    }

    [Fact]
    public void ApplyCapture_KeepsOneChordPerAction() {
        var layout = DefaultInputLayout.Create();
        GameplayBinds.ApplyCapture(layout, InputAction.CameraBookmark, new InputBinding { Key = "G" });
        Assert.Single(layout.Bindings, b => b.Action == InputAction.CameraBookmark);
        Assert.Equal("G", layout.Bindings.Single(b => b.Action == InputAction.CameraBookmark).Key);
    }

    private static BindCaptureStatus Poll(
        BindCapture capture,
        out InputBinding chord,
        string[]? keys = null,
        string[]? prevKeys = null,
        string[]? mouse = null,
        string[]? prevMouse = null,
        string[]? pad = null,
        string[]? prevPad = null,
        float dt = 1f / 60f) {
        return capture.Poll(
            keys ?? [],
            prevKeys ?? [],
            mouse ?? [],
            prevMouse ?? [],
            pad ?? [],
            prevPad ?? [],
            false,
            false,
            false,
            0,
            dt,
            out chord);
    }

    private static BindCaptureStatus Poll(
        BindCapture capture,
        string[]? keys = null,
        string[]? prevKeys = null,
        string[]? mouse = null,
        string[]? prevMouse = null,
        string[]? pad = null,
        string[]? prevPad = null,
        float dt = 1f / 60f) {
        return Poll(capture, out _, keys, prevKeys, mouse, prevMouse, pad, prevPad, dt);
    }
}
