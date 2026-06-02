using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Social;

/// <summary>
///     Header Friends dropdown + floating whisper (peer tabs only) + shared nickname context menu.
/// </summary>
public sealed class SocialChrome {
    public const int ListRowHeight = 36;
    public const int ListWidth = 340;
    public const int VisibleRows = 8;
    public const int MenuItemCount = 5;

    private readonly MenuHost _host;
    private readonly UiTextField _chat = new();
    private readonly UiTextPick _log = new();
    private readonly UiHotspot[] _listSpots = Enumerable.Range(0, VisibleRows).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot _restoreSpot = new();
    private readonly UiHotspot[] _menuSpots = Enumerable.Range(0, MenuItemCount).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot[] _tabSpots = Enumerable.Range(0, 8).Select(_ => new UiHotspot()).ToArray();
    private readonly UiHotspot _minimizeSpot = new();
    private readonly List<MenuChatLine> _lines = [];
    private readonly List<SocialNick> _nicks = [];
    private int _nickUsed;
    private MenuCommanderRow? _menu;
    private Point _menuOrigin;
    private bool _listOpen;
    private int _listScroll;
    private int _listHighlight;
    private float _poll;
    private bool _wired;

    public SocialChrome(MenuHost host) {
        _host = host;
        _chat.MaxLength = 180;
        EnsureWired();
    }

    public SocialSession Session { get; } = new();

    public bool ListOpen => _listOpen;
    public bool MenuOpen => _menu is not null;
    public bool OverlayOpen => _listOpen || _menu is not null;
    public bool WhisperVisible => Session.WhisperVisible;

    public event Action? Changed;

    public static Rectangle WhisperBounds => new(28, 612, 520, 400);

    public void ToggleList() {
        if (_listOpen) {
            CloseList();
            return;
        }

        UiLocalePicker.CloseOpen();
        UiCycleField.CloseOpen();
        _menu = null;
        _listOpen = true;
        _listHighlight = 0;
        _ = RefreshAsync();
    }

    public void CloseList() {
        _listOpen = false;
    }

    public void CloseOverlays() {
        _listOpen = false;
        _menu = null;
    }

    public bool IsSelf(string? name, int? accountId = null) {
        if (accountId is int id && id > 0 && id == _host.Studio?.AccountId) {
            return true;
        }

        var needle = (name ?? "").Trim();
        if (needle.Length == 0) {
            return false;
        }

        foreach (var mine in new[] {
            _host.Studio?.Nickname,
            _host.Studio?.Profile.Nickname,
            _host.Prefs.GameNickname,
            _host.Steam?.PersonaName
        }) {
            if (!string.IsNullOrWhiteSpace(mine)
                && string.Equals(mine.Trim(), needle, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
        }

        return false;
    }

    public bool TryOpenNick(
        Point origin,
        string? name,
        int? accountId = null,
        bool? online = null) {
        var row = Bind(name, accountId, online);
        if (row is null || IsSelf(row.Name, row.AccountId > 0 ? row.AccountId : accountId)) {
            return false;
        }

        OpenMenu(row, origin);
        return true;
    }

    public bool TryOpenNick(
        UiInputSnapshot input,
        UiInputSnapshot previous,
        Rectangle bounds,
        string? name,
        int? accountId = null,
        bool? online = null) {
        if (!input.SecondaryPressed(previous) || bounds.Width <= 0 || !bounds.Contains(input.DesignPosition)) {
            return false;
        }

        return TryOpenNick(input.DesignPosition, name, accountId, online);
    }

    public bool TryOpenText(
        UiContext context,
        UiInputSnapshot input,
        UiInputSnapshot previous,
        Vector2 origin,
        string text,
        string? name,
        float scale,
        int lineHeight = 20) {
        var shown = (name ?? "").Trim();
        if (shown.Length == 0 || !input.SecondaryPressed(previous) || string.IsNullOrEmpty(text)) {
            return false;
        }

        var idx = text.IndexOf(shown, StringComparison.Ordinal);
        if (idx < 0) {
            idx = text.IndexOf(shown, StringComparison.OrdinalIgnoreCase);
        }

        if (idx < 0) {
            return false;
        }

        var prefix = idx == 0 ? "" : text[..idx];
        var prefixW = prefix.Length == 0 ? 0 : (int)MathF.Ceiling(UiDraw.Measure(context, prefix, scale).X);
        var nameW = Math.Max(12, (int)MathF.Ceiling(UiDraw.Measure(context, text.Substring(idx, shown.Length), scale).X));
        var bounds = new Rectangle((int)origin.X + prefixW, (int)origin.Y, nameW + 6, lineHeight);
        return TryOpenNick(input, previous, bounds, name);
    }

    public bool TryOpenChat(
        UiInputSnapshot input,
        UiInputSnapshot previous,
        UiTextPick log,
        IReadOnlyList<MenuChatLine> lines) {
        if (!input.SecondaryPressed(previous) || log.HoverLine < 0 || log.HoverLine >= lines.Count) {
            return false;
        }

        var line = lines[log.HoverLine];
        return TryOpenNick(input.DesignPosition, line.FromName, line.FromId > 0 ? line.FromId : null);
    }

    public void OpenMenu(MenuCommanderRow row, Point origin) {
        if (row.AccountId <= 0 && string.IsNullOrWhiteSpace(row.Name)) {
            return;
        }

        if (IsSelf(row.Name, row.AccountId > 0 ? row.AccountId : null)) {
            return;
        }

        CloseList();
        UiLocalePicker.CloseOpen();
        UiCycleField.CloseOpen();
        _menu = row;
        _menuOrigin = origin;
    }

    public void OpenWhisper(int accountId) {
        _ = OpenWhisperAsync(accountId, null);
    }

    private MenuCommanderRow? Bind(string? name, int? accountId, bool? online) {
        if (accountId is int id && id > 0) {
            return Session.Resolve(id, name, online);
        }

        var found = Session.FindByName(name);
        if (found is not null) {
            if (online is not null) {
                found.Online = online.Value;
            }

            return found;
        }

        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) {
            return null;
        }

        return new MenuCommanderRow {
            Name = trimmed,
            Online = online ?? false
        };
    }

    private async Task OpenWhisperAsync(int accountId, string? name) {
        var id = accountId;
        if (id <= 0) {
            id = await EnsureAccountAsync(name, 0);
        }

        if (id <= 0) {
            return;
        }

        if (_host.Studio is null || !_host.RequireStudio()) {
            return;
        }

        Session.OpenWhisper(id);
        CloseOverlays();
        _chat.Placeholder = _host.T("ui.chat.placeholder");
        await LoadActiveChatAsync();
    }

    public bool TryBack() {
        if (_menu is not null) {
            _menu = null;
            return true;
        }

        if (_listOpen) {
            CloseList();
            return true;
        }

        if (_chat.Editing && WhisperVisible) {
            _host.ClearFocus();
            return true;
        }

        if (WhisperVisible) {
            Session.Minimize();
            if (ReferenceEquals(_host.FocusedField, _chat)) {
                _host.ClearFocus();
            }

            return true;
        }

        return false;
    }

    public bool HandleChords(UiInputSnapshot input, UiInputSnapshot previous) {
        if (!Session.HasTabs) {
            return false;
        }

        if (input.CloseTabPressed(previous)) {
            Session.CloseTabAt(Session.ActiveTab);
            if (Session.WhisperVisible) {
                _ = LoadActiveChatAsync();
            } else if (ReferenceEquals(_host.FocusedField, _chat)) {
                _host.ClearFocus();
            }

            return true;
        }

        if (input.ReopenTabPressed(previous)) {
            if (Session.ReopenClosedTab()) {
                _ = LoadActiveChatAsync();
            }

            return true;
        }

        var step = UiPageTabs.Step(input, previous);
        if (step == 0 || !Session.WhisperVisible) {
            return false;
        }

        Session.CycleTab(step);
        _ = LoadActiveChatAsync();
        return true;
    }

    public bool Consumes(UiInputSnapshot input) {
        if (OverlayOpen) {
            return true;
        }

        if (!WhisperVisible) {
            return false;
        }

        var box = WhisperBounds;
        if (box.Contains(input.DesignPosition)) {
            return true;
        }

        return _chat.Editing && !input.PrimaryDown;
    }

    public void ClearNicks() {
        for (var i = 0; i < _nickUsed; i++) {
            _nicks[i].Hide();
        }

        _nickUsed = 0;
    }

    public SocialNick? AddNick(Rectangle bounds, string? name, int? accountId = null, bool? online = null, object? wheel = null) {
        var trimmed = (name ?? "").Trim();
        if (bounds.Width <= 0 || trimmed.Length == 0 || IsSelf(trimmed, accountId)) {
            return null;
        }

        if (_nickUsed == _nicks.Count) {
            _nicks.Add(new SocialNick(this));
        }

        var nick = _nicks[_nickUsed++];
        nick.Bind(bounds, trimmed, accountId ?? 0, online, wheel);
        return nick;
    }

    public SocialNick? AddNickInText(
        UiContext context,
        Vector2 origin,
        string text,
        string? name,
        float scale,
        int lineHeight,
        int? accountId = null,
        bool? online = null,
        object? wheel = null) {
        if (!SocialNick.TryNameBounds(context, origin, text, name, scale, lineHeight, out var bounds)) {
            return null;
        }

        return AddNick(bounds, name, accountId, online, wheel);
    }

    public void AddChatNicks(UiContext context, UiTextPick log, IReadOnlyList<MenuChatLine> lines, object? wheel = null) {
        var row = Math.Max(14, (int)MathF.Round(log.LineHeight));
        var start = Math.Max(0, log.ViewStart);
        var last = Math.Min(lines.Count, start + log.MaxVisible);
        for (var i = start; i < last; i++) {
            var line = lines[i];
            var shown = line.FromName + ": " + line.Text;
            var origin = new Vector2(log.Origin.X, log.Origin.Y + (i - start) * log.LineHeight);
            AddNickInText(
                context,
                origin,
                shown,
                line.FromName,
                log.Scale,
                row,
                line.FromId > 0 ? line.FromId : null,
                wheel: wheel);
        }
    }

    public void AppendNicks(List<IUiFocusTarget> targets) {
        for (var i = 0; i < _nickUsed; i++) {
            if (_nicks[i].CanFocus) {
                targets.Add(_nicks[i]);
            }
        }
    }

    public void UpdateNicks(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        for (var i = 0; i < _nickUsed; i++) {
            _nicks[i].Update(context, input, previous);
        }
    }

    public void Tick(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        EnsureWired();
        ClearNicks();
        _chat.Placeholder = _host.T("ui.chat.placeholder");
        _poll += 1f / 60f;
        if (_poll > 1.25f) {
            _poll = 0;
            _ = RefreshAsync();
        }
    }

    public void UpdateOverlay(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (_listOpen) {
            UpdateList(context, input, previous);
        }

        if (_menu is not null) {
            UpdateMenu(context, input, previous);
        }
    }

    public void Draw(UiContext context) {
        for (var i = 0; i < _nickUsed; i++) {
            _nicks[i].Draw(context);
        }

        if (WhisperVisible) {
            DrawWhisper(context);
        }

        if (_listOpen) {
            DrawList(context);
        }

        if (_menu is not null) {
            DrawMenu(context);
        }
    }

    private void EnsureWired() {
        if (_wired) {
            return;
        }

        _chat.Submitted += text => { _ = SendAsync(text); };
        _restoreSpot.Clicked += () => {
            Session.Restore();
            CloseList();
            _ = LoadActiveChatAsync();
        };
        _minimizeSpot.Clicked += () => {
            Session.Minimize();
            if (ReferenceEquals(_host.FocusedField, _chat)) {
                _host.ClearFocus();
            }
        };
        for (var i = 0; i < _listSpots.Length; i++) {
            var slot = i;
            _listSpots[i].Clicked += () => ActivateListRow(slot);
        }

        for (var i = 0; i < _menuSpots.Length; i++) {
            var action = i;
            _menuSpots[i].Clicked += () => RunMenu(action);
        }

        for (var i = 0; i < _tabSpots.Length; i++) {
            var tab = i;
            _tabSpots[i].Clicked += () => {
                if (Session.SelectTab(tab)) {
                    _ = LoadActiveChatAsync();
                }
            };
        }

        _wired = true;
    }

    private void ActivateListRow(int slot) {
        var people = Session.ListPeople();
        var index = _listScroll + slot;
        if (index < 0 || index >= people.Count) {
            return;
        }

        OpenMenu(people[index], new Point(_listSpots[slot].Bounds.X + 8, _listSpots[slot].Bounds.Y + 8));
    }

    private void UpdateList(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        var people = Session.ListPeople();
        var list = ListBounds(people.Count);
        var maxScroll = Math.Max(0, people.Count - VisibleRows);
        if (list.Contains(input.DesignPosition) || MenuChrome.FriendsBounds.Contains(input.DesignPosition)) {
            var step = UiNav.WheelSteps(input);
            if (step != 0) {
                _listScroll = Math.Clamp(_listScroll + step, 0, maxScroll);
            }
        }

        _listScroll = Math.Clamp(_listScroll, 0, maxScroll);
        var listDelta = UiNav.ListSteps(input, previous);
        if (listDelta != 0 && people.Count > 0) {
            _listHighlight = UiNav.WrapIndex(_listHighlight, people.Count, listDelta);
            if (_listHighlight < _listScroll) {
                _listScroll = _listHighlight;
            } else if (_listHighlight >= _listScroll + VisibleRows) {
                _listScroll = _listHighlight - VisibleRows + 1;
            }
        }

        var restore = RestoreRow(list, people.Count);
        _restoreSpot.Bounds = restore;
        _restoreSpot.Visible = Session.HasTabs && Session.Minimized && restore.Height > 0;
        if (_restoreSpot.Visible) {
            _restoreSpot.Update(context, input, previous);
        }

        for (var i = 0; i < _listSpots.Length; i++) {
            var index = _listScroll + i;
            _listSpots[i].Bounds = ListRow(list, i, people.Count);
            _listSpots[i].Visible = index < people.Count;
            _listSpots[i].WheelScope = _listSpots;
            if (_listSpots[i].Visible) {
                _listSpots[i].Update(context, input, previous);
            }
        }

        if (input.ActivatePressed(previous) && people.Count > 0) {
            var person = people[Math.Clamp(_listHighlight, 0, people.Count - 1)];
            var row = ListRow(list, _listHighlight - _listScroll, people.Count);
            OpenMenu(person, new Point(row.X + 8, row.Y + 8));
            return;
        }

        if (input.PrimaryPressed(previous)) {
            if (MenuChrome.FriendsBounds.Contains(input.DesignPosition)) {
                CloseList();
                return;
            }

            if (!list.Contains(input.DesignPosition) && !(_menu is not null && MenuPanel().Contains(input.DesignPosition))) {
                CloseList();
            }
        }

        var shown = Math.Min(VisibleRows, Math.Max(0, people.Count - _listScroll));
        for (var i = 0; i < shown; i++) {
            var person = people[_listScroll + i];
            var row = ListRow(list, i, people.Count);
            if (row.Contains(input.DesignPosition)) {
                _listHighlight = _listScroll + i;
            }

            var mark = person.Online ? "● " : "○ ";
            var nameX = row.X + (person.Favorite ? 28 : 12);
            AddNickInText(
                context,
                new Vector2(nameX, row.Y + 8),
                mark + person.Name,
                person.Name,
                UiType.Caption,
                20,
                person.AccountId,
                person.Online);
        }
    }

    private void UpdateMenu(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (_menu is null) {
            return;
        }

        var chatOk = _menu.Online;
        for (var i = 0; i < _menuSpots.Length; i++) {
            _menuSpots[i].Bounds = MenuItem(i);
            _menuSpots[i].Visible = true;
            _menuSpots[i].Disabled = i == 0 && !chatOk;
            _menuSpots[i].Update(context, input, previous);
        }

        if (input.PrimaryPressed(previous) && !MenuPanel().Contains(input.DesignPosition)) {
            _menu = null;
        }
    }

    public void UpdateWhisper(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (!WhisperVisible) {
            return;
        }

        var box = WhisperBounds;
        _minimizeSpot.Bounds = new Rectangle(box.Right - 96, box.Y + 8, 84, 24);
        _minimizeSpot.Visible = true;
        _minimizeSpot.Update(context, input, previous);

        for (var i = 0; i < _tabSpots.Length; i++) {
            _tabSpots[i].Bounds = WhisperTab(i);
            _tabSpots[i].Visible = i < Session.Tabs.Count;
            if (_tabSpots[i].Visible) {
                _tabSpots[i].Update(context, input, previous);
                var id = Session.Tabs[i];
                var label = Session.PeerName(id);
                AddNickInText(
                    context,
                    new Vector2(_tabSpots[i].Bounds.X + 6, _tabSpots[i].Bounds.Y + 8),
                    label,
                    label,
                    UiType.Caption,
                    18,
                    id);
            }
        }

        for (var i = 0; i < Session.Tabs.Count; i++) {
            var tab = WhisperTab(i);
            var close = new Rectangle(tab.Right - 16, tab.Y + 6, 12, 12);
            if (close.Contains(input.DesignPosition) && input.PrimaryPressed(previous)) {
                Session.CloseTabAt(i);
                if (Session.WhisperVisible) {
                    _ = LoadActiveChatAsync();
                } else if (ReferenceEquals(_host.FocusedField, _chat)) {
                    _host.ClearFocus();
                }

                return;
            }
        }

        var logBox = WhisperLog();
        _log.BindChat(
            _lines.Take(12).Select(line => line.FromName + ": " + line.Text).ToList(),
            new Vector2(logBox.X, logBox.Y),
            12,
            UiType.Caption,
            logBox.Width);
        _log.Update(context, input, previous);
        _chat.Bounds = WhisperField();
        _chat.DeferClipboardChords = _log.Hovered || _log.HasSelection || _log.Doc.Armed;
        _chat.Update(context, input, previous);
        if (_chat.Editing) {
            _host.Focus(_chat);
        } else if (ReferenceEquals(_host.FocusedField, _chat)) {
            _host.ClearFocus();
        }

        if (_chat.Hovered && input.PrimaryPressed(previous)) {
            _log.Doc.ClearSelection();
        }

        AddChatNicks(context, _log, _lines);
    }

    private async Task RefreshAsync() {
        if (_host.Studio is null) {
            return;
        }

        try {
            var all = await _host.Studio.FetchCommandersAsync("all");
            Session.Apply(all, _host.Studio.AccountId);
            if (Session.ActivePeer is { } peer) {
                var lines = await _host.Studio.FetchChatAsync(peer);
                _lines.Clear();
                _lines.AddRange(lines);
                Session.NoteMessages(peer, lines.Count, viewing: WhisperVisible);
            }

            if (_listOpen) {
                foreach (var person in Session.ListPeople()) {
                    if (Session.ActivePeer == person.AccountId) {
                        continue;
                    }

                    var peek = await _host.Studio.FetchChatAsync(person.AccountId);
                    Session.NoteMessages(person.AccountId, peek.Count, viewing: false);
                }
            }
        } catch {
            // Studio dropped mid-poll; chrome stays on the last roster.
        }
    }

    private async Task LoadActiveChatAsync() {
        if (_host.Studio is null || Session.ActivePeer is not { } peer) {
            _lines.Clear();
            return;
        }

        var lines = await _host.Studio.FetchChatAsync(peer);
        _lines.Clear();
        _lines.AddRange(lines);
        Session.NoteMessages(peer, lines.Count, viewing: true);
    }

    private async Task SendAsync(string text) {
        if (string.IsNullOrWhiteSpace(text) || Session.ActivePeer is not { } peer) {
            return;
        }

        if (!_host.RequireStudio()) {
            return;
        }

        await _host.Studio!.SendChatAsync(peer, text.Trim());
        _chat.Text = "";
        await LoadActiveChatAsync();
    }

    private void RunMenu(int action) {
        if (_menu is null) {
            return;
        }

        var target = _menu;
        _menu = null;
        switch (action) {
            case 0:
                if (target.Online) {
                    _ = OpenWhisperAsync(target.AccountId, target.Name);
                }

                return;
            case 1:
                _ = OpenWhisperAsync(target.AccountId, target.Name);
                return;
            case 2:
                _ = ApplyFlag(target, (id, on) => _host.Studio?.SetFriendAsync(id, on), !target.Friend);
                return;
            case 3:
                _ = ApplyFlag(target, (id, on) => _host.Studio?.SetFavoriteAsync(id, on), !target.Favorite);
                return;
            case 4:
                _ = ApplyFlag(target, (id, on) => _host.Studio?.SetBlockAsync(id, on), !target.Blocked);
                return;
        }
    }

    private async Task<int> EnsureAccountAsync(string? name, int accountId) {
        if (accountId > 0) {
            return accountId;
        }

        if (!_host.RequireStudio()) {
            return 0;
        }

        await RefreshAsync();
        var found = Session.FindByName(name);
        if (found is { AccountId: > 0 }) {
            return found.AccountId;
        }

        _host.ShowError(_host.T("ui.error.backend_title"), _host.T("ui.social.unknown"));
        return 0;
    }

    private async Task ApplyFlag(MenuCommanderRow target, Func<int, bool, Task?> work, bool on) {
        var id = await EnsureAccountAsync(target.Name, target.AccountId);
        if (id <= 0) {
            return;
        }

        var task = work(id, on);
        if (task is not null) {
            await task;
        }

        await RefreshAsync();
        Changed?.Invoke();
    }

    private void DrawList(UiContext context) {
        var people = Session.ListPeople();
        var list = ListBounds(people.Count);
        UiMenuFrame.Panel(context, list);
        if (people.Count == 0 && !(Session.HasTabs && Session.Minimized)) {
            var wrap = new Rectangle(list.X + 14, list.Y + 16, list.Width - 28, list.Height - 24);
            var next = DrawWrapped(context, _host.T("ui.social.empty"), wrap.X, wrap.Y, wrap.Width, UiTheme.Text);
            DrawWrapped(context, _host.T("ui.social.empty_hint"), wrap.X, next + 8, wrap.Width, UiTheme.TextMuted);
            return;
        }

        if (_restoreSpot.Visible) {
            var row = _restoreSpot.Bounds;
            var hover = context.PointerLive && row.Contains(context.Pointer);
            UiMenuFrame.Button(context, row, UiControlTint.Resolve(false, false, false, hover));
            UiDraw.Text(context, _host.T("ui.social.restore"), new Vector2(row.X + 12, row.Y + 8), hover ? UiTheme.CyanSoft : UiTheme.Text, UiType.Caption);
        }

        var shown = Math.Min(VisibleRows, people.Count);
        for (var i = 0; i < shown; i++) {
            var person = people[_listScroll + i];
            var row = ListRow(list, i, people.Count);
            var hover = _listScroll + i == _listHighlight || (context.PointerLive && row.Contains(context.Pointer));
            UiMenuFrame.Button(context, row, UiControlTint.Resolve(false, false, false, hover));
            var mark = person.Online ? "● " : "○ ";
            var color = person.Online ? UiTheme.Text : UiTheme.TextMuted;
            if (hover) {
                color = UiTheme.CyanSoft;
            }

            if (person.Favorite) {
                UiDraw.Star(context, new Rectangle(row.X + 8, row.Y + 10, 14, 14), UiTheme.Gold);
            }

            var nameX = row.X + (person.Favorite ? 28 : 12);
            UiDraw.Text(context, mark + person.Name, new Vector2(nameX, row.Y + 8), color, UiType.Caption);
            var unread = Session.UnreadFor(person.AccountId);
            if (unread > 0) {
                UiDraw.CountBadge(context, new Rectangle(row.Right - 28, row.Y + 6, 22, 20), unread);
            }
        }
    }

    private void DrawMenu(UiContext context) {
        if (_menu is null) {
            return;
        }

        var labels = new[] {
            _host.T("ui.mp.chat"),
            _host.T("ui.social.send_message"),
            _menu.Friend ? _host.T("ui.mp.unfriend") : _host.T("ui.mp.friend"),
            _menu.Favorite ? _host.T("ui.mp.unfavorite") : _host.T("ui.mp.favorite"),
            _menu.Blocked ? _host.T("ui.mp.unblock") : _host.T("ui.mp.block")
        };
        UiDraw.Panel(context, MenuPanel(), UiTheme.PanelSolid, UiTheme.Orange);
        for (var i = 0; i < labels.Length; i++) {
            var row = MenuItem(i);
            var on = _menuSpots[i].Focused || (context.PointerLive && row.Contains(context.Pointer));
            if (on && !_menuSpots[i].Disabled) {
                UiDraw.OrangeEdge(context, row);
            }

            var color = i == 0 && !_menu.Online
                ? UiTheme.TextMuted
                : i == 4 && !_menu.Blocked
                    ? UiTheme.Red
                    : on
                        ? UiTheme.CyanSoft
                        : UiTheme.Text;
            UiDraw.Text(context, labels[i], new Vector2(row.X + 14, row.Y + 6), color, UiType.Caption);
        }
    }

    private void DrawWhisper(UiContext context) {
        var box = WhisperBounds;
        UiDraw.Fill(context, box, UiTheme.PanelSolid);
        UiDraw.Border(context, box, UiTheme.Orange);
        UiDraw.Fill(context, new Rectangle(box.X, box.Y, box.Width, 36), UiTheme.BgRaised);
        var title = Session.ActivePeer is { } peer
            ? _host.T("ui.social.whisper") + "  ·  " + Session.PeerName(peer)
            : _host.T("ui.social.whisper");
        UiDraw.Text(context, title, new Vector2(box.X + 12, box.Y + 8), UiTheme.Orange, UiType.Caption);
        var mini = _minimizeSpot.Bounds;
        var miniHover = context.PointerLive && mini.Contains(context.Pointer);
        UiDraw.TextRight(context, _host.T("ui.social.minimize"), new Vector2(box.Right - 12, box.Y + 8), miniHover ? UiTheme.CyanSoft : UiTheme.TextMuted, UiType.Caption);

        for (var i = 0; i < Session.Tabs.Count; i++) {
            var tab = WhisperTab(i);
            UiDraw.Fill(context, tab, i == Session.ActiveTab ? UiTheme.BgRaised : UiTheme.PanelSolid);
            if (i == Session.ActiveTab) {
                UiDraw.OrangeEdge(context, tab);
            } else {
                UiDraw.Border(context, tab, UiTheme.Border);
            }

            var label = Session.PeerName(Session.Tabs[i]);
            if (label.Length > 10) {
                label = label[..10];
            }

            UiDraw.Text(context, label, new Vector2(tab.X + 6, tab.Y + 8), UiTheme.Text, UiType.Caption);
            UiDraw.Text(context, "×", new Vector2(tab.Right - 14, tab.Y + 6), UiTheme.TextMuted, UiType.Caption);
        }

        _log.DrawLines(context, i => ChatLinePaint.Menu(_log.Doc.Line(i)));
        _chat.Draw(context);
    }

    private Rectangle ListBounds(int peopleCount) {
        var friends = MenuChrome.FriendsBounds;
        var restore = Session.HasTabs && Session.Minimized ? ListRowHeight : 0;
        var rows = peopleCount == 0 && restore == 0 ? 3 : Math.Min(VisibleRows, Math.Max(1, peopleCount));
        var height = restore + rows * ListRowHeight;
        if (peopleCount == 0 && restore == 0) {
            height = 148;
        }

        var x = friends.Right - ListWidth;
        var y = friends.Bottom + 4;
        x = Math.Clamp(x, 8, UiContext.DesignWidth - 8 - ListWidth);
        var maxBottom = UiContext.DesignHeight - UiTheme.FooterHeight - 8;
        if (y + height > maxBottom) {
            y = Math.Max(8, friends.Y - 4 - height);
        }

        return new Rectangle(x, y, ListWidth, height);
    }

    private Rectangle RestoreRow(Rectangle list, int peopleCount) {
        if (!Session.HasTabs || !Session.Minimized) {
            return Rectangle.Empty;
        }

        _ = peopleCount;
        return new Rectangle(list.X, list.Y, list.Width, ListRowHeight);
    }

    private Rectangle ListRow(Rectangle list, int visibleIndex, int peopleCount) {
        var top = list.Y + (Session.HasTabs && Session.Minimized ? ListRowHeight : 0);
        _ = peopleCount;
        return new Rectangle(list.X, top + visibleIndex * ListRowHeight, list.Width, ListRowHeight);
    }

    private Rectangle MenuPanel() {
        var w = 200;
        var h = MenuItemCount * 28;
        var x = Math.Clamp(_menuOrigin.X, 8, UiContext.DesignWidth - 8 - w);
        var y = Math.Clamp(_menuOrigin.Y, 8, UiContext.DesignHeight - UiTheme.FooterHeight - 8 - h);
        return new Rectangle(x, y, w, h);
    }

    private Rectangle MenuItem(int index) {
        var panel = MenuPanel();
        return new Rectangle(panel.X, panel.Y + index * 28, panel.Width, 26);
    }

    private static Rectangle WhisperTab(int index) {
        var box = WhisperBounds;
        return new Rectangle(box.X + 10 + index * 100, box.Y + 40, 94, 28);
    }

    private static Rectangle WhisperLog() {
        var box = WhisperBounds;
        return new Rectangle(box.X + 12, box.Y + 76, box.Width - 24, 270);
    }

    private static Rectangle WhisperField() {
        var box = WhisperBounds;
        return new Rectangle(box.X + 12, box.Bottom - 12 - UiTheme.TextFieldHeight, box.Width - 24, UiTheme.TextFieldHeight);
    }

    private static int DrawWrapped(UiContext context, string text, int x, int y, int width, Color color) {
        if (string.IsNullOrWhiteSpace(text)) {
            return y;
        }

        var line = "";
        foreach (var word in text.Replace("\r", "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && UiDraw.Measure(context, next, UiType.Caption).X > width) {
                UiDraw.Text(context, line, new Vector2(x, y), color, UiType.Caption);
                y += 20;
                line = word;
            } else {
                line = next;
            }
        }

        if (line.Length > 0) {
            UiDraw.Text(context, line, new Vector2(x, y), color, UiType.Caption);
            y += 20;
        }

        return y;
    }
}
