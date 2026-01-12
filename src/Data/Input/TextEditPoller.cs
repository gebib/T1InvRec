namespace T1InvRec.Data.Input;

/// <summary>
///     Edge + hold-repeat for <see cref="TextEditMap" />. Only call this while a text surface is actually typing.
/// </summary>
public sealed class TextEditPoller {
    public const float InitialDelaySeconds = 0.40f;
    public const float RepeatPeriodSeconds = 0.05f;

    private TextEditAction? _held;
    private float _heldSeconds;
    private int _repeatsFired;

    public void Reset() {
        _held = null;
        _heldSeconds = 0;
        _repeatsFired = 0;
    }

    public IReadOnlyList<TextEditAction> Poll(
        IReadOnlyCollection<string> keysDown,
        bool ctrl,
        bool shift,
        bool alt,
        float dt) {
        var action = TextEditMap.Match(keysDown, ctrl, shift, alt);
        if (action is null) {
            Reset();
            return [];
        }

        if (_held != action) {
            _held = action;
            _heldSeconds = 0;
            _repeatsFired = 0;
            return [action.Value];
        }

        if (!TextEditMap.Repeats(action.Value)) {
            return [];
        }

        _heldSeconds += Math.Max(0, dt);
        if (_heldSeconds < InitialDelaySeconds) {
            return [];
        }

        var extra = _heldSeconds - InitialDelaySeconds;
        var shouldHave = 1 + (int)(extra / RepeatPeriodSeconds);
        if (shouldHave <= _repeatsFired) {
            return [];
        }

        var count = Math.Min(8, shouldHave - _repeatsFired);
        _repeatsFired += count;
        if (count == 1) {
            return [action.Value];
        }

        var burst = new TextEditAction[count];
        Array.Fill(burst, action.Value);
        return burst;
    }
}
