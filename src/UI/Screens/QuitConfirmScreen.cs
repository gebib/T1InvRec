using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Infrastructure;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

public sealed class QuitConfirmScreen : UiScreen {
    private readonly UiButton _no = new();
    private readonly UiFocusList _focus = new();
    private readonly MenuHost _host;
    private readonly UiButton _yes = new();
    private bool _wired;

    public QuitConfirmScreen(MenuHost host) {
        _host = host;
    }

    public override void OnEnter() {
        _yes.Bounds = new Rectangle(620, 520, 280, 56);
        _no.Bounds = new Rectangle(1020, 520, 280, 56);
        if (!_wired) {
            _yes.Clicked += () => _host.ConfirmQuit();
            _no.Clicked += () => _host.TryBack();
            _wired = true;
        }

        _focus.Set(_host, _no, _yes);
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _yes.Text = _host.T("ui.quit.yes");
        _no.Text = _host.T("ui.quit.no");
        UiFit.Apply(context, _yes, _no);
        MenuChrome.UpdateGlobe(context, _host, input, previousInput);
        _focus.Update(input, previousInput, context);
        _yes.Update(context, input, previousInput);
        _no.Update(context, input, previousInput);
    }

    public override void Draw(UiContext context) {
        MenuBackground.Draw(context, _host.Time);
        var panel = new Rectangle(520, 340, 880, 280);
        UiDraw.Panel(context, panel, UiTheme.PanelSolid, UiTheme.Orange);
        UiDraw.TextCentered(context, _host.T("ui.quit.title"), new Rectangle(panel.X, panel.Y + 24, panel.Width, 40), UiTheme.Orange, UiType.Title);
        UiDraw.TextCentered(context, _host.T("ui.quit.confirm"), new Rectangle(panel.X, panel.Y + 80, panel.Width, 40), UiTheme.Text, UiType.Callout);
        _yes.Draw(context);
        _no.Draw(context);
        MenuChrome.Draw(context, _host, _host.T("ui.quit.title"), _host.T("ui.quit.confirm"));
    }
}
