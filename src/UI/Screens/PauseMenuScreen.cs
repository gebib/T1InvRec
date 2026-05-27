using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class PauseMenuScreen : UiScreen {
    private readonly UiButton _exit = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _load = new();
    private readonly UiButton _resume = new();
    private readonly UiButton _save = new();
    private readonly UiButton _settings = new();
    private bool _settingsOpen;
    private bool _wired;
    private bool _canForwardToSettings;
    private OptionsScreen? _options;

    public PauseMenuScreen(MenuHost host) {
        _host = host;
    }

    public bool TryBack() {
        if (_settingsOpen) {
            _options?.OnExit();
            _settingsOpen = false;
            _options = null;
            _canForwardToSettings = true;
            return true;
        }

        return false;
    }

    public bool TryForward() {
        if (_settingsOpen || !_canForwardToSettings) {
            return false;
        }

        OpenSettings();
        return true;
    }

    public override void OnEnter() {
        _resume.Bounds = MenuLayout.CenterColumn(300);
        _settings.Bounds = MenuLayout.CenterColumn(366);
        _save.Bounds = MenuLayout.CenterColumn(432);
        _load.Bounds = MenuLayout.CenterColumn(498);
        _exit.Bounds = MenuLayout.CenterColumn(564);
        _save.Disabled = true;
        _load.Disabled = true;
        if (!_wired) {
            _resume.Clicked += () => _host.ResumePause();
            _settings.Clicked += OpenSettings;
            _exit.Clicked += () => _host.ExitPauseToMenu();
            _wired = true;
        }

        _focus.Set(_resume, _settings, _save, _load, _exit);
        _settingsOpen = false;
        _canForwardToSettings = false;
        _options = null;
    }

    public override void OnExit() {
        _settingsOpen = false;
        _canForwardToSettings = false;
        _options = null;
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        if (_settingsOpen && _options is not null) {
            _options.Update(context, input, previousInput);
            return;
        }

        _resume.Text = _host.T("ui.hud.resume");
        _settings.Text = _host.T("ui.menu.options");
        _save.Text = _host.T("ui.common.save");
        _save.Hint = _host.T("ui.pause.save_disabled");
        _load.Text = _host.T("ui.common.load");
        _load.Hint = _host.T("ui.pause.load_disabled");
        _exit.Text = _host.T("ui.pause.exit_menu");
        UiFit.Apply(context, [.. Buttons()]);
        _focus.Update(input, previousInput, context);
        foreach (var button in Buttons()) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        if (_settingsOpen && _options is not null) {
            _options.Draw(context);
            return;
        }

        UiDraw.Fill(context, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), UiTheme.Overlay);
        var panel = new Rectangle(620, 220, 680, 520);
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Cyan);
        UiDraw.TextCentered(context, _host.T("ui.hud.pause"), new Rectangle(panel.X, panel.Y + 16, panel.Width, 40), UiTheme.Orange, UiType.Title);
        foreach (var button in Buttons()) {
            button.Draw(context);
        }
    }

    private void OpenSettings() {
        _options = new OptionsScreen(_host);
        _options.Closed += () => TryBack();
        _options.OnEnter();
        _settingsOpen = true;
        _canForwardToSettings = false;
    }

    private IEnumerable<UiButton> Buttons() {
        yield return _resume;
        yield return _settings;
        yield return _save;
        yield return _load;
        yield return _exit;
    }
}
