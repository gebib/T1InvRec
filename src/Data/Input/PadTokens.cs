namespace T1InvRec.Data.Input;

/// <summary>
///     Device-agnostic gamepad token names. Snapshots use <c>{padIndex}:{name}</c> (e.g. <c>0:A</c>).
/// </summary>
public static class PadTokens {
    public const float StickDead = 0.45f;
    public const float TriggerDown = 0.55f;

    public static readonly string[] Buttons = [
        "A", "B", "X", "Y", "Start", "Back", "BigButton",
        "LeftShoulder", "RightShoulder", "LeftStickPress", "RightStickPress",
        "DPadUp", "DPadDown", "DPadLeft", "DPadRight"
    ];

    public static IReadOnlyList<string> Parts(string pad) {
        if (string.IsNullOrWhiteSpace(pad)) {
            return [];
        }

        return pad.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static string Join(IEnumerable<string> parts) {
        return string.Join('+', parts.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static bool AllDown(string pad, int padIndex, IReadOnlyCollection<string> down) {
        var parts = Parts(pad);
        if (parts.Count == 0) {
            return false;
        }

        var set = down as HashSet<string> ?? new HashSet<string>(down, StringComparer.OrdinalIgnoreCase);
        foreach (var part in parts) {
            if (!PartDown(part, padIndex, set)) {
                return false;
            }
        }

        return true;
    }

    public static bool PartDown(string part, int padIndex, IReadOnlySet<string> down) {
        if (padIndex >= 0) {
            return down.Contains(padIndex + ":" + part);
        }

        foreach (var token in down) {
            var colon = token.IndexOf(':');
            if (colon >= 0 && string.Equals(token[(colon + 1)..], part, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }

            if (string.Equals(token, part, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
        }

        return false;
    }

    public static int IndexOf(string token) {
        var colon = token.IndexOf(':');
        if (colon <= 0) {
            return -1;
        }

        return int.TryParse(token[..colon], out var index) ? index : -1;
    }

    public static string NameOf(string token) {
        var colon = token.IndexOf(':');
        return colon >= 0 ? token[(colon + 1)..] : token;
    }

    public static string Pretty(string pad, int padIndex = -1, InputLabels? labels = null) {
        return (labels ?? InputLabels.English).Pad(pad, padIndex);
    }

    public static string PrettyPart(string part, InputLabels? labels = null) {
        return (labels ?? InputLabels.English).PadPart(part);
    }
}
