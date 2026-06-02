using Microsoft.Xna.Framework;
using T1InvRec.Data.Enums;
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
    private readonly List<IReadOnlyList<UiGlyphRun>> _paints = [];
    private readonly UiTextField _field = new();
    private readonly UiTextPick _log = new();
    private UiInputSnapshot _previous;

    public InGameChatController() {
        _field.MaxLength = MaxInputLength;
        _field.Submitted += OnSubmit;
    }

    public bool Open { get; private set; }

    public bool TeamOnly { get; private set; }

    public string SpeakerName { get; set; } = "Player";

    public FactionId SpeakerFaction { get; set; } = FactionId.NAAF;

    public int SpeakerRank { get; set; }

    public string SpeakerClan { get; set; } = "";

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
        _log.LineHeight = UiTypeface.LineBox(_log.Scale);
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
        DrawPlate(context);
        _log.DrawLines(context, i => i < _paints.Count ? _paints[i] : [new UiGlyphRun(_log.Doc.Line(i), UiTheme.Text)]);

        if (!Open) {
            return;
        }

        DrawTabs(context);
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
        _field.Text = "";
        _field.Visible = true;
        _field.BeginEdit();
    }

    private void OnSubmit(string text) {
        if (string.IsNullOrWhiteSpace(text)) {
            Close();
            return;
        }

        var name = string.IsNullOrWhiteSpace(SpeakerName) ? "Player" : SpeakerName.Trim();
        var stamp = ChatLinePaint.Stamp(DateTimeOffset.Now);
        var rank = ChatLinePaint.RankToken(SpeakerFaction, SpeakerRank);
        var body = text.Trim();
        _lines.Add(ChatLinePaint.Plain(stamp, rank, SpeakerClan, name, body));
        _paints.Add(ChatLinePaint.Match(
            stamp,
            rank,
            ChatLinePaint.RankColor(SpeakerFaction),
            SpeakerClan,
            name,
            body));
        while (_lines.Count > MaxLines) {
            _lines.RemoveAt(0);
            _paints.RemoveAt(0);
        }

        _field.Text = "";
        _field.BeginEdit();
    }

    private void DrawPlate(UiContext context) {
        if (!Open && _lines.Count == 0) {
            return;
        }

        var log = LogBounds();
        var field = FieldBounds();
        var plate = new Rectangle(log.X - 8, log.Y - 28, log.Width + 16, field.Bottom - (log.Y - 28) + 8);
        UiDraw.Fill(context, plate, UiTheme.Panel);
        UiDraw.Border(context, plate, UiTheme.Border);
    }

    private void DrawTabs(UiContext context) {
        var log = LogBounds();
        DrawTab(context, "ALL", log.X, log.Y - 24, !TeamOnly);
        DrawTab(context, "TEAM", log.X + 72, log.Y - 24, TeamOnly);
    }

    private static void DrawTab(UiContext context, string label, int x, int y, bool on) {
        var color = on ? UiTheme.TabOn : UiTheme.TextMuted;
        UiDraw.Text(context, label, new Vector2(x, y), color, UiType.Caption);
        if (on) {
            var w = (int)MathF.Ceiling(UiDraw.Measure(context, label, UiType.Caption).X);
            UiDraw.Fill(context, new Rectangle(x, y + 18, Math.Max(8, w), 2), UiTheme.Orange);
        }
    }

    private static Rectangle FieldBounds() {
        return new Rectangle(48, 1000, 720, UiTheme.TextFieldHeight);
    }

    private static Rectangle LogBounds() {
        return new Rectangle(48, 808, 720, 184);
    }
}
