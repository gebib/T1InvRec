using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Input;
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
    private readonly TextEditPoller _edit = new();
    private readonly UiTextPick _log = new();
    private int _previousWheel;
    private int _scrollFromBottom;
    private int _visibleLines = 4;
    private bool _wheelPrimed;
    private double _caretSeconds;
    private bool _dragging;
    private bool _primaryWasDown;
    private double _lastClickSeconds = -1;
    private Point _lastClickPos;

    public DebugTerminalOverlay(DebugTerminalSession session) {
        Session = session;
    }

    public DebugTerminalSession Session { get; }

    public CodeFont? Font { get; set; }

    public void Open() {
        Session.WriteBanner();
        _scrollFromBottom = 0;
        _wheelPrimed = false;
        _edit.Reset();
        _dragging = false;
    }

    public void OnTextInput(char character, bool ctrlOrAlt) {
        if (ctrlOrAlt) {
            return;
        }

        if (character is '\r' or '\n' or '\b' or '\t' or '\u007f') {
            return;
        }

        if (character is '`' or '~') {
            return;
        }

        Session.Insert(character);
        ShowCaret();
    }

    public void Update(GameTime gameTime, Point designPointer) {
        _caretSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        var keyboard = DeviceInput.Keyboard();
        var mouse = DeviceInput.Mouse();
        ApplyWheel(mouse.ScrollWheelValue);
        LayoutLog(out var logTop, out var pad);
        UpdateLogPick(gameTime, designPointer, mouse, logTop, pad);

        if (Pressed(keyboard, Keys.Tab)) {
            var reverse = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            Session.TabComplete(reverse ? -1 : 1);
            ShowCaret();
        } else if (Pressed(keyboard, Keys.Enter)) {
            Session.Submit();
            _scrollFromBottom = 0;
            ShowCaret();
        } else if (Pressed(keyboard, Keys.Up)) {
            Session.HistoryPrevious();
            ShowCaret();
        } else if (Pressed(keyboard, Keys.Down)) {
            Session.HistoryNext();
            ShowCaret();
        } else if (Pressed(keyboard, Keys.PageUp)) {
            _scrollFromBottom += Math.Max(1, _visibleLines - 1);
        } else if (Pressed(keyboard, Keys.PageDown)) {
            _scrollFromBottom -= Math.Max(1, _visibleLines - 1);
        } else {
            var names = keyboard.GetPressedKeys().Select(k => k.ToString()).ToArray();
            var ctrl = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl);
            var shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            var alt = keyboard.IsKeyDown(Keys.LeftAlt) || keyboard.IsKeyDown(Keys.RightAlt);
            var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            var logOwns = _log.Doc.Armed || _log.HasSelection || _log.Hovered;
            foreach (var action in _edit.Poll(names, ctrl, shift, alt, dt)) {
                if (logOwns && action is TextEditAction.Copy or TextEditAction.SelectAll) {
                    continue;
                }

                if (logOwns && _log.Doc.Armed && action is not TextEditAction.Backspace
                    and not TextEditAction.Delete
                    and not TextEditAction.DeleteWordBack
                    and not TextEditAction.DeleteWordForward
                    and not TextEditAction.Paste
                    and not TextEditAction.Cut
                    and not TextEditAction.Undo
                    and not TextEditAction.Redo) {
                    continue;
                }
                if (action == TextEditAction.MoveRight
                    && Session.Caret >= Session.InputLine.Length
                    && !Session.HasSelection
                    && Session.AcceptSuggestion()) {
                    ShowCaret();
                    continue;
                }

                if (action == TextEditAction.MoveEnd && Session.AcceptSuggestion()) {
                    ShowCaret();
                    continue;
                }

                Session.ApplyEdit(action);
                ShowCaret();
            }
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
            DrawLogLine(context, font, entry, panel.X + pad, y);
            y += CodeFont.LineHeight;
        }

        DrawScrollbar(context, panel, (int)logTop, (int)logBottom, lines.Count);

        _log.DrawHighlights(context);

        var origin = UiSnap.Point(new Vector2(panel.X + pad, panel.Bottom - inputReserve));
        var prompt = "> ";
        var line = Session.InputLine;
        var suffix = Session.SuggestionSuffix;
        if (suffix.Length > 0) {
            DrawLine(context, font, prompt + line + suffix, origin.X, origin.Y, new Color(90, 102, 118));
        }

        DrawLine(context, font, prompt + line, origin.X, origin.Y, ColorFor(DebugLogKind.Input));

        if (Session.HasSelection) {
            var sel0 = Session.SelectionStart;
            var sel1 = sel0 + Session.SelectionLength;
            var x0 = origin.X + MathF.Round(font.Measure(prompt + line[..sel0]).X);
            var x1 = origin.X + MathF.Round(font.Measure(prompt + line[..sel1]).X);
            var highlight = UiSnap.Rect(new Rectangle(
                (int)MathF.Min(x0, x1),
                (int)origin.Y + 1,
                Math.Max(2, (int)MathF.Abs(x1 - x0)),
                (int)CodeFont.LineHeight - 3));
            context.SpriteBatch.Draw(context.Pixel, highlight, new Color(255, 138, 0, 90));
        }

        var caretOn = ((int)(_caretSeconds * 2.4) % 2) == 0;
        if (caretOn) {
            var before = prompt + line[..Session.Caret];
            var caretX = origin.X + MathF.Round(font.Measure(before).X) + 1f;
            var caret = UiSnap.Rect(new Rectangle((int)caretX, (int)origin.Y + 1, 1, (int)CodeFont.LineHeight - 3));
            context.SpriteBatch.Draw(context.Pixel, caret, ColorFor(DebugLogKind.Input));
        }
    }

    public static Rectangle PanelRect() {
        var width = (int)Math.Round(UiContext.DesignWidth * WidthOfPanel);
        var height = UiContext.DesignHeight - TopInset;
        var x = (UiContext.DesignWidth - width) / 2;
        var y = UiContext.DesignHeight - height;
        return new Rectangle(x, y, width, height);
    }

    private void LayoutLog(out int logTop, out float pad) {
        var panel = PanelRect();
        pad = 16f;
        logTop = panel.Y + (int)pad + (int)CodeFont.LineHeight * 2 + 8;
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logBottom = panel.Bottom - (int)inputReserve;
        _visibleLines = Math.Max(4, (int)((logBottom - logTop) / CodeFont.LineHeight));
        ClampScroll(Session.Scrollback.Count);
    }

    private void UpdateLogPick(GameTime gameTime, Point designPointer, MouseState mouse, int logTop, float pad) {
        var panel = PanelRect();
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logBottom = panel.Bottom - (int)inputReserve;
        var start = Math.Max(0, Session.Scrollback.Count - _visibleLines - _scrollFromBottom);
        _log.LineHeight = CodeFont.LineHeight;
        _log.Origin = new Vector2(panel.X + pad, logTop);
        _log.Bounds = new Rectangle(panel.X + (int)pad, logTop, panel.Width - (int)pad * 2 - 14, Math.Max(1, logBottom - logTop));
        _log.ViewStart = start;
        _log.MaxVisible = _visibleLines;
        _log.MeasureOverride = Font is null ? null : (text => Font.Measure(text).X);
        _log.SetLines(Session.Scrollback.Select(entry => entry.Text.Replace("\t", "  ", StringComparison.Ordinal)));
        var primary = mouse.LeftButton == ButtonState.Pressed;
        var pressed = primary && !_primaryWasDown;
        var measure = _log.MeasureOverride ?? (_ => 0f);
        _log.Update((float)gameTime.TotalGameTime.TotalSeconds, designPointer, primary, pressed, false, measure);
        ApplyMouse(gameTime, designPointer, mouse);
        if (InputLineBounds().Contains(designPointer) && pressed) {
            _log.Doc.ClearSelection();
        }
    }

    public static Rectangle InputLineBounds() {
        var panel = PanelRect();
        const float pad = 16f;
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var origin = UiSnap.Point(new Vector2(panel.X + pad, panel.Bottom - inputReserve));
        return new Rectangle((int)origin.X, (int)origin.Y, panel.Width - (int)(pad * 2), (int)CodeFont.LineHeight);
    }

    private void ApplyMouse(GameTime gameTime, Point designPointer, MouseState mouse) {
        var primary = mouse.LeftButton == ButtonState.Pressed;
        var pressed = primary && !_primaryWasDown;
        var bounds = InputLineBounds();
        var hover = bounds.Contains(designPointer);
        if (hover || _dragging) {
            UiCursor.RequestText();
        }

        if (Font is not null && hover && pressed) {
            var now = gameTime.TotalGameTime.TotalSeconds;
            var dist = Math.Abs(designPointer.X - _lastClickPos.X) + Math.Abs(designPointer.Y - _lastClickPos.Y);
            var shift = DeviceInput.Keyboard().IsKeyDown(Keys.LeftShift) || DeviceInput.Keyboard().IsKeyDown(Keys.RightShift);
            if (_lastClickSeconds >= 0 && now - _lastClickSeconds <= 0.4 && dist <= 16) {
                Session.SelectWordAt(CaretFromX(designPointer.X));
                _dragging = false;
            } else {
                Session.SetCaret(CaretFromX(designPointer.X), shift);
                _dragging = true;
            }

            _lastClickSeconds = now;
            _lastClickPos = designPointer;
            ShowCaret();
        } else if (_dragging && primary && Font is not null) {
            Session.SetCaret(CaretFromX(designPointer.X), extend: true);
            ShowCaret();
        } else if (!primary) {
            _dragging = false;
        }

        _primaryWasDown = primary;
    }

    private int CaretFromX(int x) {
        var font = Font;
        if (font is null) {
            return 0;
        }

        var bounds = InputLineBounds();
        var promptWidth = font.Measure("> ").X;
        var local = x - bounds.X - promptWidth;
        var line = Session.InputLine;
        if (local <= 0 || line.Length == 0) {
            return 0;
        }

        var best = 0;
        for (var i = 1; i <= line.Length; i++) {
            var width = font.Measure(line[..i]).X;
            if (width <= local) {
                best = i;
            } else {
                var prev = font.Measure(line[..(i - 1)]).X;
                return local - prev < width - local ? i - 1 : i;
            }
        }

        return best;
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
            DebugLogKind.Banner => new Color(186, 214, 242),
            DebugLogKind.Group => new Color(198, 132, 255),
            DebugLogKind.Command => new Color(255, 210, 90),
            _ => Color.White
        };
    }

    private static void DrawLogLine(UiContext context, CodeFont font, DebugLogLine entry, float x, float y) {
        if (entry.Kind == DebugLogKind.Command) {
            var tab = entry.Text.IndexOf('\t');
            if (tab >= 0) {
                DrawLine(context, font, entry.Text[..tab], x, y, ColorFor(DebugLogKind.Command));
                var width = font.Font.MeasureString(entry.Text[..tab]).X;
                DrawLine(context, font, "  " + entry.Text[(tab + 1)..], x + width, y, new Color(140, 165, 190));
                return;
            }
        }

        DrawLine(context, font, entry.Text, x, y, ColorFor(entry.Kind));
    }

    private void ShowCaret() {
        _caretSeconds = 0;
    }

    private bool Pressed(KeyboardState keyboard, Keys key) {
        return keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    private static void DrawLine(UiContext context, CodeFont font, string text, float x, float y, Color color) {
        font.Draw(context.SpriteBatch, text, new Vector2(x, y), color);
    }
}
