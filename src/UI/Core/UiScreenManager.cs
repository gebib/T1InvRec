namespace T1InvRec.UI.Core;

public sealed class UiScreenManager {
    private UiInputSnapshot _previousInput;

    public UiScreen? ActiveScreen { get; private set; }

    public void SetScreen(UiScreen screen) {
        ActiveScreen?.OnExit();
        ActiveScreen = screen;
        screen.OnEnter();
    }

    public void Update(UiContext context) {
        if (ActiveScreen is null) {
            return;
        }

        var input = context.CaptureInput();
        ActiveScreen.Update(context, input, _previousInput);
        _previousInput = input;
    }

    public void Draw(UiContext context) {
        context.BeginFrame();
        ActiveScreen?.Draw(context);
        context.EndFrame();
    }
}
