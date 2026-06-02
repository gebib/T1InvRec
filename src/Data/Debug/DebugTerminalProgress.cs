namespace T1InvRec.Data.Debug;

/// <summary>
///     Live ASCII wait UI for a long terminal command. Drawn by the overlay, not as scrollback spam.
/// </summary>
public sealed class DebugTerminalProgress {
    public const int BarWidth = 16;
    private static readonly char[] Spin = ['|', '/', '-', '\\'];

    public bool Active { get; private set; }
    public string Label { get; private set; } = "";
    /// <summary>-1 means indeterminate spinner only.</summary>
    public int Percent { get; private set; } = -1;

    public void Begin(string label, int percent = -1) {
        Active = true;
        Label = label;
        Percent = percent;
    }

    public void Set(int percent, string? label = null) {
        Active = true;
        if (label is not null) {
            Label = label;
        }

        Percent = percent < 0 ? -1 : Math.Clamp(percent, 0, 100);
    }

    public void End() {
        Active = false;
        Label = "";
        Percent = -1;
    }

    public string Render(double seconds) {
        var spin = Spin[((int)(seconds * 8d) % Spin.Length + Spin.Length) % Spin.Length];
        if (Percent < 0) {
            return spin + "  " + Label + "...";
        }

        var filled = (int)Math.Round(BarWidth * (Percent / 100.0));
        filled = Math.Clamp(filled, 0, BarWidth);
        var bar = new string('#', filled) + new string('-', BarWidth - filled);
        return "[" + bar + "] " + Percent.ToString().PadLeft(3) + "%  " + spin + "  " + Label;
    }
}

/// <summary>One slice of a long command. Tick until it returns false.</summary>
public interface IDebugTerminalWork {
    string Label { get; }
    int Percent { get; }
    bool Tick();
    string? FinishLine { get; }
    DebugLogKind FinishKind { get; }
}

public sealed class DebugCallbackWork : IDebugTerminalWork {
    private readonly Func<bool> _tick;
    private readonly Func<string?> _finish;
    private readonly Func<int>? _percent;

    public DebugCallbackWork(
        string label,
        Func<bool> tick,
        Func<string?>? finish = null,
        DebugLogKind finishKind = DebugLogKind.Output,
        Func<int>? percent = null) {
        Label = label;
        _tick = tick;
        _finish = finish ?? (() => null);
        FinishKind = finishKind;
        _percent = percent;
    }

    public string Label { get; }
    public int Percent => _percent?.Invoke() ?? _storedPercent;
    private int _storedPercent = -1;
    public string? FinishLine { get; private set; }
    public DebugLogKind FinishKind { get; }

    public bool Tick() {
        var more = _tick();
        if (!more) {
            FinishLine = _finish();
        }

        return more;
    }
}
