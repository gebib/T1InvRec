namespace T1InvRec.Audio.Voice;

/// <summary>
///     Picks a random unit bark clip for (defId, action), avoiding immediate repeats.
/// </summary>
public sealed class UnitBarkPlayer {
    private readonly Dictionary<string, List<string>> _pools = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _last = new(StringComparer.OrdinalIgnoreCase);
    private readonly Random _rng = new();
    private DateTime _cooldownUntil = DateTime.MinValue;

    public void Add(string defId, string action, string sfxId) {
        var key = PoolKey(defId, action);
        if (!_pools.TryGetValue(key, out var list)) {
            list = [];
            _pools[key] = list;
        }

        if (!list.Contains(sfxId, StringComparer.OrdinalIgnoreCase)) {
            list.Add(sfxId);
        }
    }

    public string? Next(string defId, string action) {
        if (DateTime.UtcNow < _cooldownUntil) {
            return null;
        }

        if (!_pools.TryGetValue(PoolKey(defId, action), out var list) || list.Count == 0) {
            return null;
        }

        var key = PoolKey(defId, action);
        _last.TryGetValue(key, out var previous);
        var pick = list[_rng.Next(list.Count)];
        if (list.Count > 1) {
            for (var i = 0; i < 8 && string.Equals(pick, previous, StringComparison.OrdinalIgnoreCase); i++) {
                pick = list[_rng.Next(list.Count)];
            }
        }

        _last[key] = pick;
        _cooldownUntil = DateTime.UtcNow.AddMilliseconds(280);
        return pick;
    }

    private static string PoolKey(string defId, string action) => defId + "." + action;
}
