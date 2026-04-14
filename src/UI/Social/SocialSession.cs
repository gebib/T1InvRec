using T1InvRec.UI.Infrastructure;

namespace T1InvRec.UI.Social;

/// <summary>
///     Friends roster, unread whispers, and peer-tab state. No mail inbox — one thread per peer.
/// </summary>
public sealed class SocialSession {
    private readonly Dictionary<int, MenuCommanderRow> _people = new();
    private readonly Dictionary<int, int> _lastSeen = new();
    private readonly Dictionary<int, int> _unread = new();
    private readonly List<int> _tabs = [];
    private readonly Stack<int> _closed = new();

    public int ActiveTab { get; private set; }
    public bool Minimized { get; private set; }
    public IReadOnlyList<int> Tabs => _tabs;
    public bool HasTabs => _tabs.Count > 0;
    public bool WhisperVisible => HasTabs && !Minimized;
    public int UnreadTotal => _unread.Values.Sum();

    public int? ActivePeer =>
        _tabs.Count == 0 || ActiveTab < 0 || ActiveTab >= _tabs.Count ? null : _tabs[ActiveTab];

    public void Apply(IEnumerable<MenuCommanderRow> rows, int selfId) {
        foreach (var row in rows) {
            if (row.AccountId <= 0 || row.AccountId == selfId) {
                continue;
            }

            _people[row.AccountId] = row;
        }
    }

    public MenuCommanderRow? FindByName(string? name) {
        var needle = (name ?? "").Trim();
        if (needle.Length == 0) {
            return null;
        }

        foreach (var row in _people.Values) {
            if (string.Equals(row.Name, needle, StringComparison.OrdinalIgnoreCase)) {
                return row;
            }
        }

        return null;
    }

    public MenuCommanderRow Resolve(int accountId, string? name = null, bool? online = null) {
        if (_people.TryGetValue(accountId, out var row)) {
            if (!string.IsNullOrWhiteSpace(name)) {
                row.Name = name;
            }

            if (online is not null) {
                row.Online = online.Value;
            }

            return row;
        }

        row = new MenuCommanderRow {
            AccountId = accountId,
            Name = string.IsNullOrWhiteSpace(name) ? accountId.ToString() : name,
            Online = online ?? false
        };
        _people[accountId] = row;
        return row;
    }

    public IReadOnlyList<MenuCommanderRow> ListPeople() {
        return _people.Values
            .Where(p => p.Friend || p.Favorite)
            .OrderByDescending(p => p.Favorite)
            .ThenByDescending(p => p.Online)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public int UnreadFor(int accountId) {
        return _unread.GetValueOrDefault(accountId);
    }

    public string PeerName(int accountId) {
        return _people.TryGetValue(accountId, out var row) && !string.IsNullOrWhiteSpace(row.Name)
            ? row.Name
            : accountId.ToString();
    }

    public void NoteMessages(int peerId, int count, bool viewing) {
        if (!_lastSeen.ContainsKey(peerId)) {
            _lastSeen[peerId] = viewing ? count : 0;
        }

        if (viewing) {
            _lastSeen[peerId] = count;
            _unread[peerId] = 0;
            return;
        }

        _unread[peerId] = Math.Max(0, count - _lastSeen[peerId]);
    }

    public void OpenWhisper(int accountId) {
        if (accountId <= 0) {
            return;
        }

        Minimized = false;
        if (!_tabs.Contains(accountId)) {
            _tabs.Add(accountId);
        }

        ActiveTab = _tabs.IndexOf(accountId);
        _unread[accountId] = 0;
    }

    public bool SelectTab(int index) {
        if (index < 0 || index >= _tabs.Count) {
            return false;
        }

        ActiveTab = index;
        Minimized = false;
        _unread[_tabs[index]] = 0;
        return true;
    }

    public bool CycleTab(int step) {
        if (_tabs.Count == 0 || step == 0) {
            return false;
        }

        Minimized = false;
        ActiveTab = ((ActiveTab + step) % _tabs.Count + _tabs.Count) % _tabs.Count;
        _unread[_tabs[ActiveTab]] = 0;
        return true;
    }

    public void CloseTabAt(int index) {
        if (index < 0 || index >= _tabs.Count) {
            return;
        }

        _closed.Push(_tabs[index]);
        _tabs.RemoveAt(index);
        if (_tabs.Count == 0) {
            ActiveTab = 0;
            Minimized = false;
            return;
        }

        ActiveTab = Math.Clamp(ActiveTab > index ? ActiveTab - 1 : ActiveTab, 0, _tabs.Count - 1);
    }

    public bool ReopenClosedTab() {
        while (_closed.Count > 0) {
            var id = _closed.Pop();
            if (_tabs.Contains(id)) {
                continue;
            }

            OpenWhisper(id);
            return true;
        }

        return false;
    }

    public void Minimize() {
        if (HasTabs) {
            Minimized = true;
        }
    }

    public void Restore() {
        if (HasTabs) {
            Minimized = false;
        }
    }

    public void CloseWhisper() {
        _tabs.Clear();
        ActiveTab = 0;
        Minimized = false;
    }
}
