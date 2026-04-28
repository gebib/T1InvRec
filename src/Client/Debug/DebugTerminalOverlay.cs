using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Debug;
using T1InvRec.Data.Input;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.Client.Debug;

/// <summary>
///     Framed, movable debug window. Does not pause Sim; <c>quit</c> / <c>exit</c> / X only close this overlay.
///     Opens centered on the 1920×1080 plate; drag can leave that plate when the client is larger.
/// </summary>
public sealed class DebugTerminalOverlay {
    private static readonly Color EdgeCyan = new(80, 140, 220);
    private static readonly Color Banner = new(186, 214, 242);
    private static readonly Color Group = new(198, 132, 255);
    private static readonly Color HelpMuted = new(140, 165, 190);

    private KeyboardState _previousKeyboard;
    private readonly TextEditPoller _edit = new();
    private readonly UiTextPick _log = new();
    private int _previousWheel;
    private int _scrollFromBottom;
    private int _visibleLines = 4;
    private bool _wheelPrimed;
    private double _caretSeconds;
    private bool _caretDragging;
    private bool _logBarDragging;
    private int _logBarGrabY;
    private bool _primaryWasDown;
    private double _lastClickSeconds = -1;
    private Point _lastClickPos;
    private int _originX;
    private int _originY;
    private int _width;
    private int _height;
    private Rectangle _workArea = new(0, 0, UiContext.DesignWidth, UiContext.DesignHeight);
    private bool _windowDragging;
    private Point _windowGrab;
    private bool _closeHovered;
    private bool _closeArmed;
    private bool _closeFocused;
    private bool _captionHovered;

    public DebugTerminalOverlay(DebugTerminalSession session) {
        Session = session;
        Recenter();
    }

    public DebugTerminalSession Session { get; }

    public CodeFont? Font { get; set; }

    public void Open() {
        Session.WriteBanner();
        _scrollFromBottom = 0;
        _wheelPrimed = false;
        _edit.Reset();
        _caretDragging = false;
        _windowDragging = false;
        _closeArmed = false;
        _closeFocused = false;
        Recenter();
        ClampToWork();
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
        _closeFocused = false;
        ShowCaret();
    }

    public void Update(GameTime gameTime, Point designPointer, Rectangle workArea) {
        _workArea = workArea.Width > 0 && workArea.Height > 0
            ? workArea
            : new Rectangle(0, 0, UiContext.DesignWidth, UiContext.DesignHeight);
        ApplyRequestedSize();
        ClampToWork();
        _caretSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        var keyboard = DeviceInput.Keyboard();
        var mouse = DeviceInput.Mouse();
        var primary = mouse.LeftButton == ButtonState.Pressed;
        var pressed = primary && !_primaryWasDown;
        ApplyWheel(mouse.ScrollWheelValue);
        ApplyChrome(designPointer, primary, pressed);
        LayoutLog(out var logTop, out var pad);
        if (!_windowDragging && !_closeArmed) {
            ApplyLogBar(designPointer, logTop, pad);
            if (!_logBarDragging) {
                UpdateLogPick(gameTime, designPointer, logTop, pad, primary, pressed);
            }
        } else {
            _logBarDragging = false;
            _caretDragging = false;
        }

        if (_closeFocused && Pressed(keyboard, Keys.Enter)) {
            Session.Runtime.CloseOverlayRequested = true;
        } else if (Pressed(keyboard, Keys.Tab)) {
            var reverse = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            Session.TabComplete(reverse ? -1 : 1);
            ShowCaret();
        } else if (Pressed(keyboard, Keys.Enter)) {
            Session.Submit();
            ApplyRequestedSize();
            ClampToWork();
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
        _primaryWasDown = primary;
    }

    public void Draw(UiContext context) {
        var font = Font;
        if (font is null) {
            return;
        }

        var panel = PanelRect();
        DrawFrame(context, font, panel);

        const float pad = 16f;
        var logTop = DrawHeader(context, font, panel, pad);

        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logBottom = panel.Bottom - inputReserve;
        _visibleLines = Math.Max(4, (int)((logBottom - logTop) / CodeFont.LineHeight));
        ClampScroll(Session.Scrollback.Count);

        var lines = Session.Scrollback;
        var start = Math.Max(0, lines.Count - _visibleLines - _scrollFromBottom);
        var end = Math.Min(lines.Count, start + _visibleLines);
        var y = (float)logTop;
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
        var hint = Session.SuggestionHint;
        var ghost = suffix.Length > 0
            ? prompt + line + suffix
            : hint.Length > 0
                ? prompt + line + "  → " + hint
                : "";
        if (ghost.Length > 0) {
            DrawLine(context, font, ghost, origin.X, origin.Y, new Color(90, 102, 118));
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

    public Rectangle PanelRect() {
        return new Rectangle(_originX, _originY, _width, _height);
    }

    private void Recenter() {
        ApplyRequestedSize();
        (_originX, _originY) = DebugTerminalWindow.CenterOrigin(_width, _height);
    }

    private void ApplyRequestedSize() {
        var style = Session.Runtime.Style;
        var maxW = Math.Max(DebugTerminalWindow.MinWidth, _workArea.Width);
        var maxH = Math.Max(DebugTerminalWindow.MinHeight, _workArea.Height);
        _width = Math.Clamp(style.WindowWidth, DebugTerminalWindow.MinWidth, maxW);
        _height = Math.Clamp(style.WindowHeight, DebugTerminalWindow.MinHeight, maxH);
    }

    private void ClampToWork() {
        (_originX, _originY) = DebugTerminalWindow.ClampOrigin(
            _originX,
            _originY,
            _width,
            _height,
            _workArea.X,
            _workArea.Y,
            _workArea.Width,
            _workArea.Height);
    }

    private Rectangle CaptionRect() {
        var (x, y, w, h) = DebugTerminalWindow.CaptionBounds(_originX, _originY, _width);
        return new Rectangle(x, y, w, h);
    }

    private Rectangle CloseRect() {
        var (x, y, w, h) = DebugTerminalWindow.CloseBounds(_originX, _originY, _width);
        return new Rectangle(x, y, w, h);
    }

    private Rectangle DragRect() {
        var (x, y, w, h) = DebugTerminalWindow.DragBounds(_originX, _originY, _width);
        return new Rectangle(x, y, w, h);
    }

    private void ApplyChrome(Point pointer, bool primary, bool pressed) {
        var close = CloseRect();
        var drag = DragRect();
        _closeHovered = close.Contains(pointer);
        _captionHovered = drag.Contains(pointer) || _windowDragging;

        if (pressed && _closeHovered) {
            _closeArmed = true;
            _closeFocused = true;
            _windowDragging = false;
            return;
        }

        if (_closeArmed) {
            if (!primary) {
                if (_closeHovered) {
                    Session.Runtime.CloseOverlayRequested = true;
                }

                _closeArmed = false;
            }

            return;
        }

        if (pressed && drag.Contains(pointer)) {
            _windowDragging = true;
            _windowGrab = new Point(pointer.X - _originX, pointer.Y - _originY);
            _closeFocused = false;
        } else if (pressed) {
            _closeFocused = false;
        }

        if (_windowDragging && primary) {
            _originX = pointer.X - _windowGrab.X;
            _originY = pointer.Y - _windowGrab.Y;
            ClampToWork();
        } else if (!primary) {
            _windowDragging = false;
        }
    }

    private void DrawFrame(UiContext context, CodeFont font, Rectangle panel) {
        var style = Session.Runtime.Style;
        var fill = new Color(style.Background.R, style.Background.G, style.Background.B, style.FillAlpha);
        var captionFill = new Color(style.Background.R, style.Background.G, style.Background.B, style.CaptionAlpha);
        var frame = new Color(style.Frame.R, style.Frame.G, style.Frame.B);
        var caption = CaptionRect();
        UiDraw.Fill(context, panel, fill);
        UiDraw.Fill(context, caption, captionFill);
        UiDraw.Fill(context, new Rectangle(panel.X, caption.Bottom - 1, panel.Width, 1), EdgeCyan);
        UiDraw.Border(context, panel, frame);
        if (_windowDragging) {
            UiDraw.OrangeEdge(context, panel);
        } else if (_captionHovered || _closeHovered) {
            UiDraw.Border(context, panel, UiTheme.Cyan);
        }

        var titleY = panel.Y + (DebugTerminalWindow.CaptionHeight - CodeFont.TitleLineHeight) / 2f;
        DrawTitle(context, font, panel.X + 12, titleY);
        DrawClose(context, font, CloseRect());
    }

    private void DrawClose(UiContext context, CodeFont font, Rectangle bounds) {
        var hot = _closeHovered || _closeFocused || _closeArmed;
        if (_closeFocused || _closeArmed) {
            UiDraw.OrangeEdge(context, bounds);
        } else if (_closeHovered) {
            UiDraw.Border(context, bounds, UiTheme.Cyan);
        }

        var mark = "×";
        var face = font.Close;
        var ink = face.TextBounds(mark, Vector2.Zero);
        var inkW = ink.X2 - ink.X + 1f;
        var inkH = ink.Y2 - ink.Y + 1f;
        var pos = UiSnap.Point(new Vector2(
            bounds.X + (bounds.Width - inkW) / 2f - ink.X,
            bounds.Y + (bounds.Height - inkH) / 2f - ink.Y));
        var color = hot ? UiTheme.CyanSoft : UiTheme.Text;
        context.SpriteBatch.DrawString(face, mark, pos, color);
        context.SpriteBatch.DrawString(face, mark, pos + new Vector2(1f, 0f), color);
        context.SpriteBatch.DrawString(face, mark, pos + new Vector2(0f, 1f), color);
        context.SpriteBatch.DrawString(face, mark, pos + new Vector2(1f, 1f), color);
    }

    private int DrawHeader(UiContext context, CodeFont font, Rectangle panel, float pad) {
        var y = panel.Y + DebugTerminalWindow.CaptionHeight + pad;
        DrawControls(context, font, panel, pad, y);
        y += DebugTerminalChrome.ControlRowCount * CodeFont.LineHeight + 6f;
        context.SpriteBatch.Draw(
            context.Pixel,
            new Rectangle(panel.X, (int)y, panel.Width, 1),
            EdgeCyan);
        return HeaderBottom(panel, pad);
    }

    private static int HeaderBottom(Rectangle panel, float pad) {
        return panel.Y + DebugTerminalWindow.CaptionHeight
            + (int)pad
            + DebugTerminalChrome.ControlRowCount * (int)CodeFont.LineHeight
            + 6
            + 1
            + 6;
    }

    private static void DrawTitle(UiContext context, CodeFont font, float x, float y) {
        var title = DebugTerminalChrome.Title;

        var gold = new Color(255, 196, 72);
        var cyan = new Color(72, 220, 255);
        var span = Math.Max(1, title.Length - 1);
        for (var i = 0; i < title.Length; i++) {
            var ch = title[i].ToString();
            var color = Color.Lerp(gold, cyan, i / (float)span);
            var gx = x + font.Title.MeasureString(title[..i]).X;
            var pos = UiSnap.Point(new Vector2(gx, y));
            context.SpriteBatch.DrawString(font.Title, ch, pos, color);
            context.SpriteBatch.DrawString(font.Title, ch, pos + new Vector2(1f, 0f), color);
        }
    }

    private void DrawControls(UiContext context, CodeFont font, Rectangle panel, float pad, float y) {
        var shortcut = ColorFor(DebugLogKind.Command);
        var command = ColorFor(DebugLogKind.Input);
        var items = DebugTerminalChrome.Rows(new InputLabels(UiLocalizationBridge.Get));
        var rows = DebugTerminalChrome.ControlRowCount;
        var inner = panel.Width - pad * 2;
        var colW = inner / 2f;
        var keyCol = 0f;
        foreach (var (keys, _) in items) {
            keyCol = Math.Max(keyCol, font.Measure(keys).X);
        }

        for (var i = 0; i < items.Count; i++) {
            var col = i < rows ? 0 : 1;
            var row = i < rows ? i : i - rows;
            var left = panel.X + pad + col * colW;
            var top = y + row * CodeFont.LineHeight;
            var (keys, hint) = items[i];
            var label = DebugTerminalChrome.IsTypedCommand(keys) ? command : shortcut;
            DrawLine(context, font, keys, left, top, label);
            DrawLine(context, font, " : " + hint, left + keyCol, top, EdgeCyan);
        }
    }

    private void LayoutLog(out int logTop, out float pad) {
        var panel = PanelRect();
        pad = 16f;
        logTop = HeaderBottom(panel, pad);
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logBottom = panel.Bottom - (int)inputReserve;
        _visibleLines = Math.Max(4, (int)((logBottom - logTop) / CodeFont.LineHeight));
        ClampScroll(Session.Scrollback.Count);
    }

    private void UpdateLogPick(
        GameTime gameTime,
        Point designPointer,
        int logTop,
        float pad,
        bool primary,
        bool pressed) {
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
        var measure = _log.MeasureOverride ?? (_ => 0f);
        _log.Update((float)gameTime.TotalGameTime.TotalSeconds, designPointer, primary, pressed, false, measure);
        ApplyMouse(gameTime, designPointer, primary, pressed);
        if (InputLineBounds().Contains(designPointer) && pressed) {
            _log.Doc.ClearSelection();
        }
    }

    private Rectangle InputLineBounds() {
        var panel = PanelRect();
        const float pad = 16f;
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var origin = UiSnap.Point(new Vector2(panel.X + pad, panel.Bottom - inputReserve));
        return new Rectangle((int)origin.X, (int)origin.Y, panel.Width - (int)(pad * 2), (int)CodeFont.LineHeight);
    }

    private void ApplyMouse(GameTime gameTime, Point designPointer, bool primary, bool pressed) {
        var bounds = InputLineBounds();
        var hover = bounds.Contains(designPointer);
        if (hover || _caretDragging) {
            UiCursor.RequestText();
        }

        if (Font is not null && hover && pressed) {
            var now = gameTime.TotalGameTime.TotalSeconds;
            var dist = Math.Abs(designPointer.X - _lastClickPos.X) + Math.Abs(designPointer.Y - _lastClickPos.Y);
            var shift = DeviceInput.Keyboard().IsKeyDown(Keys.LeftShift) || DeviceInput.Keyboard().IsKeyDown(Keys.RightShift);
            if (_lastClickSeconds >= 0 && now - _lastClickSeconds <= 0.4 && dist <= 16) {
                Session.SelectWordAt(CaretFromX(designPointer.X));
                _caretDragging = false;
            } else {
                Session.SetCaret(CaretFromX(designPointer.X), shift);
                _caretDragging = true;
            }

            _lastClickSeconds = now;
            _lastClickPos = designPointer;
            ShowCaret();
        } else if (_caretDragging && primary && Font is not null) {
            Session.SetCaret(CaretFromX(designPointer.X), extend: true);
            ShowCaret();
        } else if (!primary) {
            _caretDragging = false;
        }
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

    private void ApplyLogBar(Point designPointer, int logTop, float pad) {
        var panel = PanelRect();
        var inputReserve = pad + CodeFont.LineHeight + 10f;
        var logBottom = panel.Bottom - (int)inputReserve;
        var track = LogBarTrack(panel, logTop, logBottom);
        var lineCount = Session.Scrollback.Count;
        var max = Math.Max(0, lineCount - _visibleLines);
        var offset = max - _scrollFromBottom;
        var mouse = DeviceInput.Mouse();
        var primary = mouse.LeftButton == ButtonState.Pressed;
        offset = UiDraw.ScrollByPointer(
            track,
            offset,
            _visibleLines,
            lineCount,
            designPointer,
            true,
            primary,
            primary && !_primaryWasDown,
            ref _logBarDragging,
            ref _logBarGrabY);
        _scrollFromBottom = max - offset;
        ClampScroll(lineCount);
    }

    private void DrawScrollbar(UiContext context, Rectangle panel, int logTop, int logBottom, int lineCount) {
        var track = LogBarTrack(panel, logTop, logBottom);
        var max = Math.Max(0, lineCount - _visibleLines);
        var offset = max - _scrollFromBottom;
        UiDraw.VScroll(context, track, offset, _visibleLines, lineCount, _logBarDragging);
    }

    private static Rectangle LogBarTrack(Rectangle panel, int logTop, int logBottom) {
        return new Rectangle(panel.Right - 4 - UiDraw.ScrollWidth, logTop, UiDraw.ScrollWidth, Math.Max(1, logBottom - logTop));
    }

    private Color ColorFor(DebugLogKind kind) {
        var style = Session.Runtime.Style;
        return kind switch {
            DebugLogKind.Input => Rgb(style.Input),
            DebugLogKind.Output => Rgb(style.Output),
            DebugLogKind.Error => Rgb(style.Error),
            DebugLogKind.Banner => Banner,
            DebugLogKind.Group => Group,
            DebugLogKind.Command => Rgb(style.Command),
            _ => Color.White
        };
    }

    private static Color Rgb(DebugRgb rgb, byte alpha = 255) {
        return new Color(rgb.R, rgb.G, rgb.B, alpha);
    }

    private void DrawLogLine(UiContext context, CodeFont font, DebugLogLine entry, float x, float y) {
        if (entry.Kind == DebugLogKind.Command) {
            var tab = entry.Text.IndexOf('\t');
            if (tab >= 0) {
                DrawLine(context, font, entry.Text[..tab], x, y, ColorFor(DebugLogKind.Command));
                var width = font.Font.MeasureString(entry.Text[..tab]).X;
                DrawLine(context, font, "  " + entry.Text[(tab + 1)..], x + width, y, HelpMuted);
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
