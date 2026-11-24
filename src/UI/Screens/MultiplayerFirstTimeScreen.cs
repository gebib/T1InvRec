using Microsoft.Xna.Framework;
using T1InvRec.Data.Hardware;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class MultiplayerFirstTimeScreen : UiScreen {
    private readonly UiButton _continue = new();
    private readonly UiButton _profile = new();
    private readonly UiButton _back = new();
    private readonly UiCycleField _area = new();
    private readonly UiCheckbox _includeRank = new();
    private readonly UiTextField _nick = new();
    private readonly MenuHost _host;
    private readonly UiFocusList _focus = new();
    private bool _wired;

    public MultiplayerFirstTimeScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _nick.Bounds = new Rectangle(700, 360, 520, 44);
        _nick.Placeholder = _host.T("ui.profile.nickname");
        _nick.MaxLength = 32;
        _nick.Text = string.IsNullOrWhiteSpace(_host.Prefs.GameNickname)
            ? _host.Studio?.Profile.Nickname ?? _host.Steam?.PersonaName ?? ""
            : _host.Prefs.GameNickname;
        _includeRank.Bounds = new Rectangle(560, 430, 800, 36);
        _includeRank.Checked = !_host.Prefs.HideSystemRank;
        _area.Bounds = new Rectangle(560, 520, 800, 44);
        _area.LabelAbove = true;
        _area.Options = ["global", "americas", "europe", "asia"];
        _area.Index = Math.Max(0, _area.Options.ToList().IndexOf(_host.Prefs.MatchmakingArea));
        _profile.Bounds = new Rectangle(560, 900, 240, 52);
        _continue.Bounds = new Rectangle(840, 900, 240, 52);
        _back.Bounds = new Rectangle(1120, 900, 240, 52);
        if (!_wired) {
            _continue.Clicked += Continue;
            _profile.Clicked += () => _host.OpenProfile();
            _back.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _ = _host.Studio?.RefreshAsync();
        LayoutNick();
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _continue.Text = _host.T("ui.common.continue");
        _profile.Text = _host.T("ui.mp.profile");
        _back.Text = _host.T("ui.common.back");
        _area.Label = _host.T("ui.mp.area");
        _includeRank.Label = _host.T("ui.mp.include_system_rank");
        UiFit.Apply(context, _profile, _continue, _back);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        LayoutNick();
        _focus.Set(_host, _nick, _includeRank, _area, _profile, _continue, _back);
        _focus.Update(input, previousInput, context);
        _includeRank.Update(context, input, previousInput);
        _area.Update(context, input, previousInput);
        _nick.Update(context, input, previousInput);
        if (_nick.Editing) {
            _host.Focus(_nick);
        } else if (ReferenceEquals(_host.FocusedField, _nick)) {
            _host.ClearFocus();
        }

        _continue.Update(context, input, previousInput);
        _profile.Update(context, input, previousInput);
        _back.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        SystemHardwarePanel.Draw(context, _host, 48, 96);
        UiDraw.Text(context, _host.T("ui.mp.first_title"), new Vector2(560, 280), UiTheme.Text, UiType.Title);
        UiDraw.Text(context, _host.T("ui.profile.nickname"), new Vector2(560, 330), UiTheme.TextMuted, UiType.Small);
        var tag = RankPrefix();
        if (_includeRank.Checked && PrefixWidth() > 0 && !string.IsNullOrWhiteSpace(tag)) {
            var prefix = PrefixRect();
            var color = SystemRankPaint.Color(tag);
            UiDraw.Fill(context, prefix, UiTheme.BgRaised);
            UiDraw.Border(context, prefix, color);
            UiDraw.TextCentered(context, SystemRankCatalog.Bracket(tag), prefix, color, UiType.Small);
        }

        _nick.Draw(context);
        _includeRank.Draw(context);
        _area.Draw(context);
        _profile.Draw(context);
        _continue.Draw(context);
        _back.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.mp.title"), "");
    }

    private void Continue() {
        if (!_host.RequireStudio()) {
            return;
        }

        if (!string.IsNullOrWhiteSpace(_nick.Text)) {
            _host.Prefs.GameNickname = _nick.Text.Trim();
            _ = _host.Studio!.SetNicknameAsync(_host.Prefs.GameNickname);
        }

        _host.Prefs.HideSystemRank = !_includeRank.Checked;
        _host.Prefs.MatchmakingArea = _area.Value;
        _host.SavePrefs();
        if (_host.Studio is { IsConnected: true }) {
            _ = _host.Studio.SetHideSystemRankAsync(!_includeRank.Checked);
            _ = _host.Studio.SetMatchmakingAreaAsync(_area.Value);
        }

        _host.TryBack();
        _host.OpenCustomGames();
    }

    private void LayoutNick() {
        if (!_includeRank.Checked || string.IsNullOrWhiteSpace(RankPrefix())) {
            _nick.Bounds = new Rectangle(560, 356, 800, 44);
            return;
        }

        _nick.Bounds = new Rectangle(700, 356, 660, 44);
    }

    private Rectangle PrefixRect() {
        return new Rectangle(560, 356, 128, 44);
    }

    private int PrefixWidth() {
        return _includeRank.Checked ? 128 : 0;
    }

    private string RankPrefix() {
        return _host.SystemRankTag();
    }
}
