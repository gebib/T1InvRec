namespace T1InvRec.Data.Input;

/// <summary>
///     Top context wins. ToggleTerminal / Always bindings are evaluated regardless of top.
/// </summary>
public sealed class InputContextStack {
    private readonly List<InputContext> _stack = [InputContext.Menu];

    public InputContext Base {
        get => _stack[0];
        set {
            _stack[0] = value;
            if (_stack.Count == 0) {
                _stack.Add(value);
            }
        }
    }

    public InputContext Top => _stack[^1];

    public bool TerminalOpen => _stack.Contains(InputContext.Terminal);

    public bool TextOpen => _stack.Contains(InputContext.Text);

    public bool PauseOpen => _stack.Contains(InputContext.Pause);

    /// <summary>
    ///     When the terminal overlay is top, gameplay key binds stay off unless this is false
    ///     (player clicked the world). Mouse gameplay still passes through either way.
    /// </summary>
    public bool OverlayCapturesKeys { get; set; } = true;

    public IReadOnlyList<InputContext> Snapshot => _stack.ToArray();

    public void SetBase(InputContext context) {
        _stack.Clear();
        _stack.Add(context);
    }

    public void Push(InputContext context) {
        if (_stack[^1] == context) {
            return;
        }

        _stack.Add(context);
    }

    public bool TryPop(InputContext context) {
        if (_stack.Count <= 1) {
            return false;
        }

        if (_stack[^1] != context) {
            return false;
        }

        _stack.RemoveAt(_stack.Count - 1);
        return true;
    }

    public bool Matches(InputBinding binding) {
        if (binding.Contexts.Count == 0 || binding.Contexts.Contains(InputContext.Always)) {
            return true;
        }

        if (binding.Contexts.Contains(Top)) {
            return true;
        }

        if (Top == InputContext.Text
            && binding.Contexts.Contains(InputContext.Gameplay)
            && !InputChord.HasKey(binding)) {
            return true;
        }

        if (Top == InputContext.Terminal && binding.Contexts.Contains(InputContext.Gameplay)) {
            return !InputChord.HasKey(binding) || !OverlayCapturesKeys;
        }

        return false;
    }
}
