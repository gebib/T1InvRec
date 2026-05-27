using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

/// <summary>
///     Main menu: four commands plus Intel / Replays / Options. Brand lockups stay untranslated.
/// </summary>
public sealed class MainMenuScreen : UiScreen {
    private readonly UiButton _editor = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _intel = new();
    private readonly UiButton _multiplayer = new();
    private readonly UiButton _options = new();
    private readonly UiButton _quit = new();
    private readonly UiButton _replays = new();
    private readonly UiButton _single = new();
    private bool _wired;

    public MainMenuScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _single.Bounds = MenuLayout.MainButtons(0);
        _multiplayer.Bounds = MenuLayout.MainButtons(1);
        _editor.Bounds = MenuLayout.MainButtons(2);
        _quit.Bounds = MenuLayout.MainButtons(3);
        _intel.Bounds = new Rectangle(870, 558, UiTheme.IconSize, UiTheme.IconSize);
        _replays.Bounds = new Rectangle(938, 558, UiTheme.IconSize, UiTheme.IconSize);
        _options.Bounds = new Rectangle(1006, 558, UiTheme.IconSize, UiTheme.IconSize);
        foreach (var icon in new[] { _intel, _replays, _options }) {
            icon.Style = UiButtonStyle.Compact;
            icon.UseAtlas = false;
            icon.GlowOnHover = true;
        }

        if (!_wired) {
            _single.Clicked += () => _host.OpenSinglePlayer();
            _multiplayer.Clicked += () => _host.OpenMultiplayer();
            _editor.Clicked += () => _host.RequestEditor();
            _quit.Clicked += () => _host.OpenQuitConfirm();
            _intel.Clicked += () => _host.OpenProfile();
            _replays.Clicked += () => _host.OpenReplays();
            _options.Clicked += () => _host.OpenOptions();
            _wired = true;
        }

        _focus.Set(_host, _single, _multiplayer, _editor, _quit, _intel, _replays, _options);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        RefreshLabels();
        UiFit.Apply(context, [.. Buttons()]);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        foreach (var button in Buttons()) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        foreach (var button in Buttons()) {
            button.Draw(context);
        }

        UiDraw.Soldier(context, UiDraw.Inflate(_intel.Bounds, -8, -8), _intel.Hovered || _intel.Focused ? UiTheme.CyanSoft : UiTheme.Text);
        UiDraw.Film(context, UiDraw.Inflate(_replays.Bounds, -8, -8), _replays.Hovered || _replays.Focused ? UiTheme.CyanSoft : UiTheme.Text);
        UiDraw.Gear(context, UiDraw.Inflate(_options.Bounds, -8, -8), _options.Hovered || _options.Focused ? UiTheme.CyanSoft : UiTheme.Text);
        MenuChrome.Draw(context, _host, "", _focus.Hint);
    }

    private void RefreshLabels() {
        _single.Text = _host.T("ui.menu.single_player");
        _single.Hint = _host.T("ui.menu.hint.single_player");
        _multiplayer.Text = _host.T("ui.menu.multiplayer");
        _multiplayer.Hint = _host.T("ui.menu.hint.multiplayer");
        _editor.Text = _host.T("ui.menu.editor");
        _editor.Hint = _host.T("ui.menu.hint.editor");
        _quit.Text = _host.T("ui.menu.quit");
        _quit.Hint = _host.T("ui.menu.hint.quit");
        _intel.Hint = _host.T("ui.menu.profile");
        _replays.Hint = _host.T("ui.mp.replays");
        _options.Hint = _host.T("ui.menu.options");
        _intel.Text = "";
        _replays.Text = "";
        _options.Text = "";
    }

    private IEnumerable<UiButton> Buttons() {
        yield return _single;
        yield return _multiplayer;
        yield return _editor;
        yield return _quit;
        yield return _intel;
        yield return _replays;
        yield return _options;
    }
}
