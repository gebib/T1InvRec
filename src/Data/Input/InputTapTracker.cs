namespace T1InvRec.Data.Input;

/// <summary>
///     Counts rapid taps on the same key (T/TT, P/PP, Y/YY/YYY).
/// </summary>
public sealed class InputTapTracker {
    private readonly Dictionary<string, (int Count, TimeSpan Last)> _taps = new(StringComparer.Ordinal);
    private readonly TimeSpan _window;

    public InputTapTracker(TimeSpan? window = null) {
        _window = window ?? TimeSpan.FromMilliseconds(350);
    }

    public int Register(string keyId, TimeSpan now) {
        if (_taps.TryGetValue(keyId, out var state) && now - state.Last <= _window) {
            var count = state.Count + 1;
            _taps[keyId] = (count, now);
            return count;
        }

        _taps[keyId] = (1, now);
        return 1;
    }
}
