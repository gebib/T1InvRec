using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Debug;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Typed overlay over the current view. Does not pause Sim; <c>quit</c> only closes this overlay.
///     Sits on the bottom-center of the 1920×1080 frame at 90% width and nearly full height.
/// </summary>
public sealed class DebugTerminalOverlay {
    public const float WidthOfPanel = 0.9f;
    public const int TopInset = 16;

    private KeyboardState _previousKeyboard;
    private int _previousWheel;
    private int _scrollFromBottom;
    private int _visibleLines = 4;
    private bool _wheelPrimed;
    private double _caretSeconds;

    public DebugTerminalOverlay(DebugTerminalSession session) {
        Session = session;
    }

    public DebugTerminalSession Session { get; }

    public CodeFont? Font { get; set; }

    public void Open() {
        Session.WriteBanner();
        _scrollFromBottom = 0;
        _wheelPrimed = false;
    }

    public void OnTextInput(char character, bool ctrlOrAlt) {
        if (ctrlOrAlt) {
            return;
        }

        if (character is '\r' or '\n' or '\b' or '\t' or '\u007f') {
            return;
        }

        Session.Insert(character);
    }

    public void Update(GameTime gameTime) {
        _caretSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        ApplyWheel(mouse.ScrollWheelValue);

        if (Pressed(keyboard, Keys.Enter)) {
            Session.Submit();
            _scrollFromBottom = 0;
        } else if (Pressed(keyboard, Keys.Back)) {
            Session.Backspace();
        } else if (Pressed(keyboard, Keys.Delete)) {
            Session.Delete();
        } else if (Pressed(keyboard, Keys.Left)) {
            Session.MoveCaret(-1);
        } else if (Pressed(keyboard, Keys.Right)) {
            Session.MoveCaret(1);
        } else if (Pressed(keyboard, Keys.Home)) {
            Session.MoveCaretToStart();
        } else if (Pressed(keyboard, Keys.End)) {
            Session.MoveCaretToEnd();
        } else if (Pressed(keyboard, Keys.Up)) {
            Session.HistoryPrevious();
        } else if (Pressed(keyboard, Keys.Down)) {
            Session.HistoryNext();
        } else if (Pressed(keyboard, Keys.PageUp)) {
            _scrollFromBottom += Math.Max(1, _visibleLines - 1);
        } else if (Pressed(keyboard, Keys.PageDown)) {
            _scrollFromBottom -= Math.Max(1, _visibleLines - 1);
        }

        ClampScroll(Session.Scrollback.Count);
        _previousKeyboard = keyboard;
    }

    public void Draw(UiContext context) {
        var font = Font;
        if (font is null) {
            return;
        }

        var panel = PanelRect();
        context.SpriteBatch.Draw(context.Pixel, panel, new Color(8, 12, 22, 230));
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(panel.X, panel.Y, panel.Width, 2), new Color(80, 140, 220));

        const float pad = 16f;
        var y = panel.Y + pad;
        DrawLine(context, font, UiLocalizationBridge.Get("ui.terminal.title"), panel.X + pad, y, Color.White);
        y += CodeFont.LineHeight;
        DrawLine(context, font, UiLocalizationBridge.Get("ui.terminal.hint"), panel.X + pad, y, new Color(154, 165, 206));
        y += CodeFont.LineHeight + 8f;

        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logTop = y;
        var logBottom = panel.Bottom - inputReserve;
        _visibleLines = Math.Max(4, (int)((logBottom - logTop) / CodeFont.LineHeight));
        ClampScroll(Session.Scrollback.Count);

        var lines = Session.Scrollback;
        var start = Math.Max(0, lines.Count - _visibleLines - _scrollFromBottom);
        var end = Math.Min(lines.Count, start + _visibleLines);
        for (var i = start; i < end; i++) {
            var entry = lines[i];
            DrawLine(context, font, entry.Text, panel.X + pad, y, ColorFor(entry.Kind));
            y += CodeFont.LineHeight;
        }

        DrawScrollbar(context, panel, (int)logTop, (int)logBottom, lines.Count);

        var caretOn = ((int)(_caretSeconds * 2) % 2) == 0;
        var caret = caretOn ? "|" : " ";
        var before = Session.InputLine[..Session.Caret];
        var after = Session.InputLine[Session.Caret..];
        DrawLine(context, font, "> " + before + caret + after, panel.X + pad, panel.Bottom - inputReserve, ColorFor(DebugLogKind.Input));
    }

    public static Rectangle PanelRect() {
        var width = (int)Math.Round(UiContext.DesignWidth * WidthOfPanel);
        var height = UiContext.DesignHeight - TopInset;
        var x = (UiContext.DesignWidth - width) / 2;
        var y = UiContext.DesignHeight - height;
        return new Rectangle(x, y, width, height);
    }

    private void ApplyWheel(int wheel) {
        if (!_wheelPrimed) {
            _previousWheel = wheel;
            _wheelPrimed = true;
            return;
        }

        var delta = wheel - _previousWheel;
        _previousWheel = wheel;
        if (delta == 0) {
            return;
        }

        var notches = delta / 120;
        if (notches == 0) {
            notches = Math.Sign(delta);
        }

        _scrollFromBottom += notches * 3;
    }

    private void ClampScroll(int lineCount) {
        var max = Math.Max(0, lineCount - _visibleLines);
        _scrollFromBottom = Math.Clamp(_scrollFromBottom, 0, max);
    }

    private void DrawScrollbar(UiContext context, Rectangle panel, int logTop, int logBottom, int lineCount) {
        var trackHeight = Math.Max(1, logBottom - logTop);
        var bar = new Rectangle(panel.Right - 14, logTop, 6, trackHeight);
        context.SpriteBatch.Draw(context.Pixel, bar, new Color(24, 32, 48, 180));
        if (lineCount <= _visibleLines) {
            return;
        }

        var thumbHeight = Math.Max(24, (int)(trackHeight * (_visibleLines / (float)lineCount)));
        var max = lineCount - _visibleLines;
        var t = 1f - (_scrollFromBottom / (float)max);
        var thumbY = bar.Y + (int)Math.Round((trackHeight - thumbHeight) * t);
        context.SpriteBatch.Draw(context.Pixel, new Rectangle(bar.X, thumbY, bar.Width, thumbHeight), new Color(80, 140, 220, 220));
    }

    private static Color ColorFor(DebugLogKind kind) {
        return kind switch {
            DebugLogKind.Input => new Color(255, 158, 48),
            DebugLogKind.Output => new Color(110, 214, 132),
            DebugLogKind.Error => new Color(255, 86, 74),
            _ => Color.White
        };
    }

    private bool Pressed(KeyboardState keyboard, Keys key) {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    private static void DrawLine(UiContext context, CodeFont font, string text, float x, float y, Color color) {
        font.Draw(context.SpriteBatch, text, new Vector2(x, y), color);
    }
}
