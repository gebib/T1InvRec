using Microsoft.Xna.Framework;
using T1InvRec.Data.Hardware;
using T1InvRec.Data.Menus;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class ProfileScreen : UiScreen {
    private readonly UiButton _back = new();
    private readonly UiButton _createClan = new();
    private readonly UiButton _deleteClan = new();
    private readonly UiButton _joinClan = new();
    private readonly UiButton _accept = new();
    private readonly UiButton _kick = new();
    private readonly UiTextField _nick = new();
    private readonly UiTextField _clanName = new();
    private readonly UiCycleField _clans = new();
    private readonly UiCycleField _requests = new();
    private readonly UiCycleField _members = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private IReadOnlyList<MenuClanRow> _clanRows = [];
    private IReadOnlyList<MenuClanRequest> _requestRows = [];
    private IReadOnlyList<MenuClanMember> _memberRows = [];
    private bool _wired;
    private bool _nickEditing;

    public ProfileScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _nick.Bounds = new Rectangle(80, 160, 520, 44);
        _nick.Placeholder = _host.T("ui.profile.nickname");
        _nick.MaxLength = 32;
        _clanName.Bounds = new Rectangle(80, 320, 360, 44);
        _clanName.Placeholder = _host.T("ui.profile.clan_name");
        _clanName.MaxLength = 24;
        _createClan.Bounds = new Rectangle(460, 320, 240, 44);
        _clans.Bounds = new Rectangle(80, 430, 620, 44);
        _clans.LabelAbove = true;
        _joinClan.Bounds = new Rectangle(80, 490, 240, 44);
        _deleteClan.Bounds = new Rectangle(340, 490, 280, 44);
        _requests.Bounds = new Rectangle(980, 160, 620, 44);
        _requests.LabelAbove = true;
        _accept.Bounds = new Rectangle(980, 220, 280, 44);
        _members.Bounds = new Rectangle(980, 320, 620, 44);
        _members.LabelAbove = true;
        _kick.Bounds = new Rectangle(980, 380, 280, 44);
        _back.Bounds = MenuLayout.CenterColumn(980);
        if (!_wired) {
            _createClan.Clicked += () => _ = CreateClanAsync();
            _deleteClan.Clicked += () => _ = DeleteClanAsync();
            _joinClan.Clicked += () => _ = JoinClanAsync();
            _accept.Clicked += () => _ = AcceptAsync();
            _kick.Clicked += () => _ = KickAsync();
            _nick.Submitted += text => { _ = SaveNickAsync(); };
            _clans.Changed += index => { _ = LoadMembersAsync(); };
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _ = LoadAsync();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _back.Text = _host.T("ui.common.back");
        _createClan.Text = _host.T("ui.profile.create_clan");
        _deleteClan.Text = _host.T("ui.profile.delete_selected");
        _joinClan.Text = _host.T("ui.profile.join_clan");
        _accept.Text = _host.T("ui.profile.accept_player");
        _kick.Text = _host.T("ui.profile.kick");
        _clans.Label = _host.T("ui.profile.clans");
        _requests.Label = _host.T("ui.profile.requests");
        _members.Label = _host.T("ui.profile.members");
        var selected = SelectedClan();
        var mine = selected?.IsMine == true;
        var member = selected?.IsMember == true;
        _createClan.Disabled = _host.Studio?.Profile.OwnClanId is > 0;
        _deleteClan.Disabled = !mine;
        _joinClan.Disabled = selected is null || member;
        _accept.Disabled = !mine || _requestRows.Count == 0;
        _kick.Disabled = !mine || _memberRows.Count == 0;
        UiFit.Apply(context, _createClan, _joinClan, _deleteClan, _accept, _kick, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _requests.Layout(context);
        _members.Layout(context);
        if (_requestRows.Count > 0) {
            var request = _requestRows[Math.Clamp(_requests.Index, 0, _requestRows.Count - 1)];
            AddCycleNick(context, _requests, request.FromName, request.FromId);
        }

        if (_memberRows.Count > 0) {
            var person = _memberRows[Math.Clamp(_members.Index, 0, _memberRows.Count - 1)];
            AddCycleNick(context, _members, person.Name, person.AccountId);
        }

        var targets = new List<IUiFocusTarget> {
            _nick, _clanName, _createClan, _clans, _joinClan, _deleteClan, _requests, _accept, _members, _kick, _back
        };
        _host.Social.AppendNicks(targets);
        _focus.Set(_host, [.. targets]);
        _focus.Update(input, previousInput, context);
        if (!_nick.Focused && !_nick.Editing) {
            var nameHit = new Rectangle(80, 160, 520, 44);
            if (nameHit.Contains(input.DesignPosition) && input.PrimaryPressed(previousInput)) {
                _focus.Focus(_nick);
            }
        }

        _nick.Update(context, input, previousInput);
        _clanName.Update(context, input, previousInput);
        _nickEditing = _nick.Focused || _nick.Editing;
        if (_nick.Editing) {
            _host.Focus(_nick);
        } else if (_clanName.Editing) {
            _host.Focus(_clanName);
        } else if (ReferenceEquals(_host.FocusedField, _nick) || ReferenceEquals(_host.FocusedField, _clanName)) {
            _host.ClearFocus();
        }

        _clans.Update(context, input, previousInput);
        _requests.Update(context, input, previousInput);
        _members.Update(context, input, previousInput);
        _host.Social.UpdateNicks(context, input, previousInput);
        _createClan.Update(context, input, previousInput);
        _deleteClan.Update(context, input, previousInput);
        _joinClan.Update(context, input, previousInput);
        _accept.Update(context, input, previousInput);
        _kick.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    private void AddCycleNick(UiContext context, UiCycleField field, string name, int accountId) {
        var box = field.ValueRect();
        if (string.IsNullOrWhiteSpace(name) || box.Width <= 0) {
            return;
        }

        var size = UiDraw.Measure(context, name, UiType.Small);
        var x = box.X + (int)((box.Width - size.X) * 0.5f);
        var y = box.Y + (int)((box.Height - size.Y) * 0.5f);
        _host.Social.AddNick(new Rectangle(x, y, Math.Max(10, (int)size.X), Math.Max(14, (int)size.Y)), name, accountId);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        UiDraw.Panel(context, new Rectangle(48, 100, 860, 820), UiTheme.PanelSolid, UiTheme.CyanSoft);
        UiDraw.Text(context, _host.T("ui.profile.callsign"), new Vector2(80, 120), UiTheme.Orange, UiType.Body);
        if (_nickEditing) {
            _nick.Draw(context);
        } else {
            var nick = DisplayNick();
            UiDraw.Text(context, nick, new Vector2(80, 168), UiTheme.Text, UiType.Label);
            UiDraw.Text(context, _host.T("ui.profile.click_nick"), new Vector2(80, 214), UiTheme.TextMuted, UiType.Caption);
        }

        UiDraw.Text(context, RankCatalog.DisplayName(_host.Prefs.RankLevel), new Vector2(80, 250), UiTheme.Orange, UiType.Small);
        UiDraw.Text(context, _host.T("ui.profile.new_clan"), new Vector2(80, 292), UiTheme.Orange, UiType.Small);
        _clanName.Draw(context);
        _createClan.Draw(context);
        _clans.Draw(context);
        _joinClan.Draw(context);
        _deleteClan.Draw(context);

        UiDraw.Panel(context, new Rectangle(948, 100, 924, 820), UiTheme.PanelSolid, UiTheme.Border);
        UiDraw.Text(context, _host.T("ui.profile.clan_manage"), new Vector2(980, 120), UiTheme.Orange, UiType.Body);
        _requests.Draw(context);
        _accept.Draw(context);
        _members.Draw(context);
        _kick.Draw(context);
        UiDraw.Text(context, _host.T("ui.profile.clan_help"), new Vector2(980, 460), UiTheme.TextMuted, UiType.Caption);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.profile.title"), DisplayNick());
    }

    private string DisplayNick() {
        if (!string.IsNullOrWhiteSpace(_nick.Text)) {
            return _nick.Text;
        }

        return string.IsNullOrWhiteSpace(_host.Prefs.GameNickname)
            ? CallsignFormat.Shown(
                _host.Steam?.PersonaName ?? _host.Studio?.Nickname ?? _host.T("ui.profile.offline_name"),
                _host.SystemRankTag(),
                _host.Prefs.HideSystemRank)
            : _host.OwnCallsign();
    }

    private MenuClanRow? SelectedClan() {
        if (_clanRows.Count == 0) {
            return null;
        }

        return _clanRows[Math.Clamp(_clans.Index, 0, _clanRows.Count - 1)];
    }

    private async Task LoadAsync() {
        if (_host.Studio is null) {
            return;
        }

        if (!_host.Studio.IsConnected) {
            return;
        }

        await _host.Studio.RefreshAsync();
        _clanRows = await _host.Studio.FetchClansAsync();
        _clans.Options = _clanRows.Select(c => c.Name).ToList();
        if (string.IsNullOrWhiteSpace(_nick.Text)) {
            _nick.Text = string.IsNullOrWhiteSpace(_host.Studio.Profile.Nickname)
                ? _host.Prefs.GameNickname
                : _host.Studio.Profile.Nickname;
        }

        _requestRows = await _host.Studio.FetchClanRequestsAsync();
        _requests.Options = _requestRows.Select(r => r.FromName).ToList();
        await LoadMembersAsync();
    }

    private async Task LoadMembersAsync() {
        if (_host.Studio is null || SelectedClan() is not { } clan) {
            _memberRows = [];
            _members.Options = [];
            return;
        }

        _memberRows = await _host.Studio.FetchClanMembersAsync(clan.Id);
        _members.Options = _memberRows.Select(m => m.Name + (m.IsOwner ? " *" : "")).ToList();
    }

    private async Task SaveNickAsync() {
        var name = _nick.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) {
            return;
        }

        _host.Prefs.GameNickname = name;
        _host.SavePrefs();
        _nickEditing = false;
        if (!_host.RequireStudio()) {
            return;
        }

        await _host.Studio!.SetNicknameAsync(name);
    }

    private async Task CreateClanAsync() {
        if (!_host.RequireStudio()) {
            return;
        }

        var name = _clanName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name)) {
            _host.ShowError(_host.T("ui.profile.title"), _host.T("ui.profile.clan_name_needed"));
            return;
        }

        if (!await _host.Studio!.CreateClanAsync(name)) {
            _host.ShowStudioError();
            return;
        }

        _clanName.Text = "";
        await LoadAsync();
    }

    private async Task DeleteClanAsync() {
        if (!_host.RequireStudio() || SelectedClan()?.IsMine != true) {
            return;
        }

        await _host.Studio!.DeleteOwnClanAsync();
        await LoadAsync();
    }

    private async Task JoinClanAsync() {
        if (!_host.RequireStudio() || SelectedClan() is not { } clan) {
            return;
        }

        if (!await _host.Studio!.RequestJoinClanAsync(clan.Id)) {
            _host.ShowStudioError();
            return;
        }

        await LoadAsync();
    }

    private async Task AcceptAsync() {
        if (!_host.RequireStudio() || _requestRows.Count == 0) {
            return;
        }

        var req = _requestRows[Math.Clamp(_requests.Index, 0, _requestRows.Count - 1)];
        if (!await _host.Studio!.AcceptClanRequestAsync(req.FromId)) {
            _host.ShowStudioError();
            return;
        }

        await LoadAsync();
    }

    private async Task KickAsync() {
        if (!_host.RequireStudio() || _memberRows.Count == 0) {
            return;
        }

        var member = _memberRows[Math.Clamp(_members.Index, 0, _memberRows.Count - 1)];
        if (member.IsOwner) {
            return;
        }

        if (!await _host.Studio!.KickClanMemberAsync(member.AccountId)) {
            _host.ShowStudioError();
            return;
        }

        await LoadAsync();
    }
}
