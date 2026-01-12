namespace T1InvRec.UI.Core;

public sealed class UiScreenManager {
    private readonly Stack<UiScreen> _stack = new();
    private UiInputSnapshot _previousInput;

    public UiScreen? ActiveScreen => _stack.Count > 0 ? _stack.Peek() : null;

    public int Depth => _stack.Count;
    public Func<UiContext, UiInputSnapshot, UiInputSnapshot, bool>? PreUpdate { get; set; }
    public Action<UiContext>? AfterDraw { get; set; }

    public void SetScreen(UiScreen screen) {
        while (_stack.Count > 0) {
            _stack.Pop().OnExit();
        }

        _stack.Push(screen);
        screen.OnEnter();
    }

    public void Push(UiScreen screen) {
        ActiveScreen?.OnExit();
        _stack.Push(screen);
        screen.OnEnter();
    }

    public bool TryPop() {
        if (_stack.Count <= 1) {
            return false;
        }

        var current = _stack.Pop();
        current.OnExit();
        ActiveScreen?.OnEnter();
        return true;
    }

    public void Update(UiContext context) {
        if (ActiveScreen is null) {
            return;
        }

        var input = context.CaptureInput();
        if (PreUpdate?.Invoke(context, input, _previousInput) == true) {
            _previousInput = input;
            return;
        }

        ActiveScreen.Update(context, input, _previousInput);
        _previousInput = input;
    }

    public void Draw(UiContext context) {
        context.BeginFrame();
        ActiveScreen?.Draw(context);
        AfterDraw?.Invoke(context);
        context.EndFrame();
    }
}
