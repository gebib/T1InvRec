namespace T1InvRec.Data.Input;

/// <summary>
///     Extra pulses after the initial key-down edge: delay, then a steady period.
///     The first action is the edge; this only fires while the control stays down.
/// </summary>
public sealed class HoldRepeat {
    public const float DelaySeconds = 0.22f;
    public const float PeriodSeconds = 0.04f;

    private float _held;
    private int _fired;

    public void Reset() {
        _held = 0;
        _fired = 0;
    }

    public int Extra(bool down, float dt, int maxBurst = 1) {
        if (!down) {
            Reset();
            return 0;
        }

        _held += Math.Max(0, dt);
        if (_held < DelaySeconds) {
            return 0;
        }

        var shouldHave = 1 + (int)((_held - DelaySeconds) / PeriodSeconds);
        if (shouldHave <= _fired) {
            return 0;
        }

        var count = Math.Min(Math.Max(1, maxBurst), shouldHave - _fired);
        _fired += count;
        return count;
    }
}
