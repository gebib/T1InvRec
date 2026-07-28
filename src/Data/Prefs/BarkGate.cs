namespace T1InvRec.Data.Prefs;

/// <summary>
///     Classic RTS voice lock: rapid click-move-attack does not stack a bark per click.
///     EVA train / insufficient-funds lines use the same order lock.
///     Westwood-style — one acknowledge, then silence until the gap elapses.
/// </summary>
public sealed class BarkGate {
    public const float SelectGapSeconds = 1.1f;
    public const float OrderGapSeconds = 2.05f;

    private float _selectLock;
    private float _orderLock;

    public void Tick(float dt) {
        var step = Math.Max(0f, dt);
        _selectLock = Math.Max(0f, _selectLock - step);
        _orderLock = Math.Max(0f, _orderLock - step);
    }

    public bool TrySelect(int frequency) {
        return Try(ref _selectLock, AudioMixer.AckGapSeconds(frequency, SelectGapSeconds));
    }

    public bool TryOrder(int frequency) {
        return Try(ref _orderLock, AudioMixer.AckGapSeconds(frequency, OrderGapSeconds));
    }

    private static bool Try(ref float lockLeft, float gap) {
        if (float.IsPositiveInfinity(gap) || lockLeft > 0f) {
            return false;
        }

        lockLeft = gap;
        return true;
    }
}
