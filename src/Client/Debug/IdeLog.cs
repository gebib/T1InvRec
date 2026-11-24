using System.Diagnostics;
using T1InvRec.Data.Debug;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Debug IDE terminal. Holds lines until boot vitals print, then Console + Trace.
///     Release (no studio profiler) stays Trace-only and does not buffer.
/// </summary>
internal static class IdeLog {
    private static readonly List<string> Held = [];
    private static bool _vitalsPrinted;

    public static void Line(string line) {
        if (!ClientDevTools.CompiledIn) {
            Trace.WriteLine(line);
            return;
        }

        if (!_vitalsPrinted) {
            Held.Add(line);
            return;
        }

        Write(line);
    }

    public static void WriteVitals(IEnumerable<string> lines, Action<string>? also = null) {
        foreach (var line in lines) {
            Write(line);
            also?.Invoke(line);
        }

        _vitalsPrinted = true;
        foreach (var line in Held) {
            Write(line);
            also?.Invoke(line);
        }

        Held.Clear();
    }

    private static void Write(string line) {
        Console.WriteLine(line);
        Trace.WriteLine(line);
    }
}
