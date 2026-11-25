using Microsoft.Xna.Framework;
using T1InvRec.Data.Gameplay;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.HUD;

/// <summary>
///     In-match B composer: note, exclusive type, PLACE MARK. Click elsewhere cancels.
/// </summary>
public sealed class TacticalMarkComposer {
    public const int PanelW = 280;
    public const int PanelH = 248;

    private readonly UiTextField _note = new();
    private readonly UiCheckbox _attack = new() { Compact = true };
    private readonly UiCheckbox _defend = new() { Compact = true };
    private readonly UiCheckbox _danger = new() { Compact = true };
    private readonly UiCheckbox _build = new() { Compact = true };
    private readonly UiButton _place = new() {
        UseAtlas = false,
        Style = UiButtonStyle.Compact,
        ActivateOnConfirm = true
    };
    private UiInputSnapshot _previous;
    private bool _skipOutside;
    private TacticalMarkKind _kind = TacticalMarkKind.Danger;

    public TacticalMarkComposer() {
        _note.MaxLength = TacticalMarkRules.MaxNoteChars;
        _note.Wrap = false;
        _note.MinLines = 1;
        _note.MaxLines = 1;
        _attack.Changed += on => Select(TacticalMarkKind.Attack, on);
        _defend.Changed += on => Select(TacticalMarkKind.Defend, on);
        _danger.Changed += on => Select(TacticalMarkKind.Danger, on);
        _build.Changed += on => Select(TacticalMarkKind.Build, on);
        _place.Clicked += Confirm;
    }

    public bool Open { get; private set; }

    public Rectangle Bounds { get; private set; }

    public int TileX { get; private set; }

    public int TileY { get; private set; }

    public event Action<int, int, TacticalMarkKind, string>? Placed;

    public void OpenAt(int tileX, int tileY, int screenX, int screenY, int viewW, int viewH) {
        TileX = tileX;
        TileY = tileY;
        Open = true;
        _skipOutside = true;
        _kind = TacticalMarkKind.Danger;
        _note.Text = "";
        SyncChecks();
        var x = Math.Clamp(screenX + 8, 8, Math.Max(8, viewW - PanelW - 8));
        var y = Math.Clamp(screenY + 8, 8, Math.Max(8, viewH - PanelH - 8));
        Bounds = new Rectangle(x, y, PanelW, PanelH);
        _note.BeginEdit();
    }

    public void Close() {
        if (!Open) {
            return;
        }

        Open = false;
        _note.EndEdit();
        _note.Focused = false;
        Bounds = Rectangle.Empty;
    }

    public void AcceptChar(char c) {
        if (Open) {
            _note.AcceptChar(c);
        }
    }

    public void AcceptString(string text) {
        if (Open) {
            _note.AcceptString(text);
        }
    }

    public bool BlocksPointer(Point screen) {
        return Open && Bounds.Width > 0 && Bounds.Contains(screen);
    }

    public void Update(UiContext context, UiInputSnapshot input) {
        if (!Open) {
            _previous = input;
            return;
        }

        Layout();
        _attack.Label = T("ui.mark.attack");
        _defend.Label = T("ui.mark.defend");
        _danger.Label = T("ui.mark.danger");
        _build.Label = T("ui.mark.build");
        _place.Text = T("ui.mark.place");
        _note.Placeholder = T("ui.mark.note_placeholder");
        var rgb = TacticalMarkRules.TypeRgb;
        _attack.Swatch = Swatch(rgb(TacticalMarkKind.Attack));
        _defend.Swatch = Swatch(rgb(TacticalMarkKind.Defend));
        _danger.Swatch = Swatch(rgb(TacticalMarkKind.Danger));
        _build.Swatch = Swatch(rgb(TacticalMarkKind.Build));

        _note.Update(context, input, _previous);
        _attack.Update(context, input, _previous);
        _defend.Update(context, input, _previous);
        _danger.Update(context, input, _previous);
        _build.Update(context, input, _previous);
        _place.Update(context, input, _previous);

        if (_skipOutside) {
            _skipOutside = false;
            _previous = input;
            return;
        }

        if (input.PrimaryPressed(_previous) && !Bounds.Contains(input.DesignPosition)) {
            Close();
        }

        _previous = input;
    }

    public void Draw(UiContext context) {
        if (!Open) {
            return;
        }

        UiDraw.Fill(context, Bounds, new Color(18, 22, 28, 236));
        UiDraw.Border(context, Bounds, UiTheme.Orange);
        UiDraw.Text(context, T("ui.mark.title"), new Vector2(Bounds.X + 12, Bounds.Y + 10), UiTheme.Text, UiType.Label);
        _note.Draw(context);
        _attack.Draw(context);
        _defend.Draw(context);
        _danger.Draw(context);
        _build.Draw(context);
        _place.Draw(context);
    }

    private void Layout() {
        var x = Bounds.X + 12;
        var y = Bounds.Y + 40;
        var inner = Bounds.Width - 24;
        _note.Bounds = new Rectangle(x, y, inner, 32);
        y += 44;
        var col = inner / 2;
        _attack.Bounds = new Rectangle(x, y, col, 28);
        _defend.Bounds = new Rectangle(x + col, y, col, 28);
        y += 32;
        _danger.Bounds = new Rectangle(x, y, col, 28);
        _build.Bounds = new Rectangle(x + col, y, col, 28);
        y += 44;
        _place.Bounds = new Rectangle(x, y, inner, 36);
    }

    private void Select(TacticalMarkKind kind, bool on) {
        if (!on && _kind == kind) {
            SyncChecks();
            return;
        }

        if (on) {
            _kind = kind;
        }

        SyncChecks();
    }

    private void SyncChecks() {
        _attack.Checked = _kind == TacticalMarkKind.Attack;
        _defend.Checked = _kind == TacticalMarkKind.Defend;
        _danger.Checked = _kind == TacticalMarkKind.Danger;
        _build.Checked = _kind == TacticalMarkKind.Build;
    }

    private void Confirm() {
        if (!Open) {
            return;
        }

        var tx = TileX;
        var ty = TileY;
        var kind = _kind;
        var note = TacticalMarkCodec.Sanitize(_note.Text);
        Close();
        Placed?.Invoke(tx, ty, kind, note);
    }

    private static string T(string key) {
        return UiLocalizationBridge.Get(key);
    }

    private static Color Swatch((byte R, byte G, byte B) rgb) {
        return new Color(rgb.R, rgb.G, rgb.B);
    }
}
