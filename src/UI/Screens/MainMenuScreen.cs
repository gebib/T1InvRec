using Microsoft.Xna.Framework;
using T1InvRec.Data.Localization;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Screens;

/// <summary>
///     Main menu — layout and behavior in C# (MonoGame UI module).
/// </summary>
public sealed class MainMenuScreen : UiScreen {
    private readonly UiLabel _backendStatus = new();
    private readonly UiButton _editorButton = new();
    private readonly Dictionary<string, UiButton> _languageButtons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Action? _onEditorRequested;
    private readonly Func<string>? _statusLine;
    private readonly UiLabel _welcome = new();
    private bool _editorButtonWired;

    public MainMenuScreen(Action? onEditorRequested = null, Func<string>? statusLine = null) {
        _onEditorRequested = onEditorRequested;
        _statusLine = statusLine;
    }

    public override void OnEnter() {
        UiLocalizationBridge.EnsureReady();
        BuildEditorButton();
        BuildLanguageButtons();
        ApplyLocale(UiLocalizationBridge.CurrentLocale);
        UiLocalizationBridge.LocaleChanged += OnLocaleChanged;
    }

    public override void OnExit() {
        UiLocalizationBridge.LocaleChanged -= OnLocaleChanged;
    }

    private void BuildEditorButton() {
        _editorButton.Bounds = new Rectangle(760, 480, 400, 52);
        _editorButton.Text = "Editor";
        if (!_editorButtonWired) {
            _editorButton.Clicked += () => _onEditorRequested?.Invoke();
            _editorButtonWired = true;
        }
    }

    private void BuildLanguageButtons() {
        _languageButtons.Clear();

        const int buttonWidth = 200;
        const int buttonHeight = 44;
        const int gap = 12;
        var locales = LocaleCatalog.All;
        var totalWidth = locales.Count * buttonWidth + (locales.Count - 1) * gap;
        var startX = (UiContext.DesignWidth - totalWidth) / 2;
        const int y = 620;

        for (var i = 0; i < locales.Count; i++) {
            var locale = locales[i];
            var button = new UiButton {
                Bounds = new Rectangle(startX + i * (buttonWidth + gap), y, buttonWidth, buttonHeight),
                Text = locale.NativeName
            };
            button.Clicked += () => ApplyLocale(locale.Code);
            _languageButtons[locale.Code] = button;
        }
    }

    private void OnLocaleChanged(string localeCode) {
        ApplyLocale(localeCode);
    }

    private void ApplyLocale(string localeCode) {
        if (!UiLocalizationBridge.TrySetLocale(localeCode)) {
            return;
        }

        foreach (var (code, button) in _languageButtons) {
            button.Selected = string.Equals(code, localeCode, StringComparison.OrdinalIgnoreCase);
        }

        _welcome.Text = UiLocalizationBridge.Get("ui.menu.welcome");
    }

    public override void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previousInput) {
        _editorButton.Update(context, input, previousInput);

        foreach (var button in _languageButtons.Values) {
            button.Update(context, input, previousInput);
        }
    }

    public override void Draw(UiContext context) {
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight), new Color(26, 26, 30));

        _welcome.Position = new Vector2(UiContext.DesignWidth * 0.5f, 360f);
        _welcome.Scale = 1.35f;
        var welcomeSize = SpriteFontText.Measure(context.Font, _welcome.Text, _welcome.Scale);
        _welcome.Position = new Vector2((UiContext.DesignWidth - welcomeSize.X) * 0.5f, 320f);
        _welcome.Draw(context);

        _editorButton.Draw(context);

        foreach (var button in _languageButtons.Values) {
            button.Draw(context);
        }

        _backendStatus.Text = _statusLine?.Invoke() ?? "";
        _backendStatus.Scale = 0.7f;
        _backendStatus.Color = new Color(154, 165, 206);
        var statusSize = SpriteFontText.Measure(context.Font, _backendStatus.Text, _backendStatus.Scale);
        _backendStatus.Position = new Vector2((UiContext.DesignWidth - statusSize.X) * 0.5f, 980f);
        _backendStatus.Draw(context);
    }
}
