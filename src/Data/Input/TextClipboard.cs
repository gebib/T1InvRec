namespace T1InvRec.Data.Input;

/// <summary>
///     In-process clipboard used by the frozen text-edit map. Optional OS hooks can be set by the client.
/// </summary>
public static class TextClipboard {
    private static string _contents = "";

    public static Func<string>? TryGetOs { get; set; }
    public static Action<string>? TrySetOs { get; set; }

    public static void Set(string text) {
        _contents = text ?? "";
        TrySetOs?.Invoke(_contents);
    }

    public static string Get() {
        var os = TryGetOs?.Invoke();
        if (!string.IsNullOrEmpty(os)) {
            _contents = os;
        }

        return _contents;
    }
}
