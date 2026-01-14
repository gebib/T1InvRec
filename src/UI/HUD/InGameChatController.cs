using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.HUD;

/// <summary>
///     In-match all/team chat. Uses the same frozen text-edit field as menus; gameplay binds stay off while it is open.
/// </summary>
public sealed class InGameChatController {
    public const int MaxLines = 8;
    public const int MaxInputLength = 180;

    private readonly List<string> _lines = [];
    private readonly UiTextField _field = new();
    private readonly UiTextPick _log = new();
    private UiInputSnapshot _previous;

    public InGameChatController() {
        _field.MaxLength = MaxInputLength;
        _field.Submitted += OnSubmit;
    }

    public bool Open { get; private set; }

    public bool TeamOnly { get; private set; }

    public UiTextField Field => _field;

    public IReadOnlyList<string> Lines => _lines;

    public void OpenAll() {
        OpenWith(team: false);
    }

    public void OpenTeam() {
        OpenWith(team: true);
    }

    public void Close() {
        Open = false;
        TeamOnly = false;
        _field.Focused = false;
        _field.Text = "";
    }

    public void Update(UiContext context, UiInputSnapshot input) {
        var log = LogBounds();
        _log.Bounds = log;
        _log.Origin = new Vector2(log.X, log.Y);
        _log.Scale = UiType.Caption;
        _log.LineHeight = _lines.Count == 0
            ? UiTypeface.LineBox(_log.Scale)
            : UiTypeface.LineBox(_log.Scale, string.Join('\n', _lines));
        _log.MaxVisible = MaxLines;
        _log.ViewStart = 0;
        _log.SetLines(_lines);
        _log.Update(context, input, _previous);

        _field.Bounds = FieldBounds();
        _field.Placeholder = UiLocalizationBridge.Get("ui.chat.placeholder");
        _field.Visible = Open;
        _field.Focused = Open;
        _field.DeferClipboardChords = _log.Hovered || _log.HasSelection || _log.Doc.Armed;
        _field.Update(context, input, _previous);
        if (Open && _field.Hovered && input.PrimaryPressed(_previous)) {
            _log.Doc.ClearSelection();
        }

        _previous = input;
    }

    public void Draw(UiContext context) {
        _log.DrawLines(context, UiTheme.Text);

        if (!Open) {
            return;
        }

        var label = TeamOnly
            ? UiLocalizationBridge.Get("ui.hud.team_chat")
            : UiLocalizationBridge.Get("ui.hud.chat");
        UiDraw.Text(context, label, new Vector2(_field.Bounds.X, _field.Bounds.Y - 28), UiTheme.Orange, UiType.Caption);
        _field.Draw(context);
    }

    public void AcceptChar(char c) {
        if (Open) {
            _field.AcceptChar(c);
        }
    }

    private void OpenWith(bool team) {
        Open = true;
        TeamOnly = team;
        _field.Focused = true;
        _field.Text = "";
        _field.Visible = true;
    }

    private void OnSubmit(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            Close();
            return;
        }

        var prefix = TeamOnly
            ? UiLocalizationBridge.Get("ui.hud.team_chat")
            : UiLocalizationBridge.Get("ui.hud.chat");
        _lines.Add(prefix + ": " + text.Trim());
        while (_lines.Count > MaxLines) {
            _lines.RemoveAt(0);
        }

        _field.Text = "";
        _field.Focused = true;
    }

    private static Rectangle FieldBounds() {
        return new Rectangle(48, 1000, 720, 40);
    }

    private static Rectangle LogBounds() {
        return new Rectangle(48, 808, 720, 184);
    }
}
