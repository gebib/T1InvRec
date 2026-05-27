namespace T1InvRec.UI.Core;

public sealed class UiScreenManager {
    private readonly Stack<UiScreen> _stack = new();
    private readonly Stack<UiScreen> _forward = new();
    private UiInputSnapshot _previousInput;

    public UiScreen? ActiveScreen => _stack.Count > 0 ? _stack.Peek() : null;

    public int Depth => _stack.Count;
    public bool CanGoForward => _forward.Count > 0;
    public Func<UiContext, UiInputSnapshot, UiInputSnapshot, bool>? PreUpdate { get; set; }
    public Action<UiContext>? AfterDraw { get; set; }

    public void SetScreen(UiScreen screen) {
        while (_stack.Count > 0) {
            _stack.Pop().OnExit();
        }

        DiscardForward();
        _stack.Push(screen);
        screen.OnEnter();
    }

    public void Push(UiScreen screen) {
        if (ReferenceEquals(ActiveScreen, screen)) {
            return;
        }

        if (_stack.Contains(screen)) {
            while (_stack.Count > 1 && !ReferenceEquals(ActiveScreen, screen)) {
                var current = _stack.Pop();
                current.OnExit();
                _forward.Push(current);
            }

            ActiveScreen?.OnEnter();
            return;
        }

        DiscardForward();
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
        _forward.Push(current);
        ActiveScreen?.OnEnter();
        return true;
    }

    public bool TryForward() {
        if (_forward.Count == 0) {
            return false;
        }

        ActiveScreen?.OnExit();
        var next = _forward.Pop();
        _stack.Push(next);
        next.OnEnter();
        return true;
    }

    private UiScreen? _hoverSfxScreen;

    public void Update(UiContext context) {
        if (ActiveScreen is null) {
            return;
        }

        if (!ReferenceEquals(ActiveScreen, _hoverSfxScreen)) {
            _hoverSfxScreen = ActiveScreen;
            context.ResetHoverSfx();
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

    private void DiscardForward() {
        _forward.Clear();
    }
}
