#if T1_DEVTOOLS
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
    private static readonly Color TitleInk = new(0xE0, 0xDC, 0xB8);
    private static readonly Color Banner = new(196, 220, 236);
    private static readonly Color HelpMuted = new(156, 178, 192);
    private static readonly Color GhostInk = new(132, 150, 164);

    private double _progressClock;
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

    /// <summary>Typed keys go here. Clicking the world clears this so gameplay binds work.</summary>
    public bool KeyboardFocus { get; private set; } = true;

    public bool ContainsDesign(Point designPointer) => PanelRect().Contains(designPointer);

    public void Open() {
        Session.WriteBanner();
        _scrollFromBottom = 0;
        _wheelPrimed = false;
        _edit.Reset();
        _caretDragging = false;
        _windowDragging = false;
        _closeArmed = false;
        _closeFocused = false;
        KeyboardFocus = true;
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
        _progressClock += gameTime.ElapsedGameTime.TotalSeconds;
        var keyboard = DeviceInput.Keyboard();
        var mouse = DeviceInput.Mouse();
        var primary = mouse.LeftButton == ButtonState.Pressed;
        var pressed = primary && !_primaryWasDown;
        if (pressed) {
            KeyboardFocus = PanelRect().Contains(designPointer);
        }

        if (PanelRect().Contains(designPointer) || _logBarDragging) {
            ApplyWheel(mouse.ScrollWheelValue);
        } else {
            _previousWheel = mouse.ScrollWheelValue;
            _wheelPrimed = true;
        }

        ApplyChrome(designPointer, primary, pressed);
        LayoutLog(out var logTop, out var pad);
        var overPanel = PanelRect().Contains(designPointer);
        if (overPanel && !_windowDragging && !_closeArmed) {
            ApplyLogBar(designPointer, logTop, pad);
            if (!_logBarDragging) {
                UpdateLogPick(gameTime, designPointer, logTop, pad, primary, pressed);
            }
        } else if (!overPanel) {
            _logBarDragging = false;
            _caretDragging = false;
        }

        if (!KeyboardFocus) {
            ClampScroll(Session.Scrollback.Count);
            _previousKeyboard = keyboard;
            _primaryWasDown = primary;
            return;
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

        var inputReserve = InputReserve();
        var logBottom = panel.Bottom - inputReserve;
        _visibleLines = Math.Max(4, (int)((logBottom - logTop) / CodeFont.LineHeight));
        ClampScroll(Session.Scrollback.Count);

        var lines = Session.Scrollback;
        var start = Math.Max(0, lines.Count - _visibleLines - _scrollFromBottom);
        var end = Math.Min(lines.Count, start + _visibleLines);
        _log.DrawHighlights(context);
        var y = (float)logTop;
        for (var i = start; i < end; i++) {
            var entry = lines[i];
            DrawLogLine(context, font, entry, panel, pad, y);
            y += CodeFont.LineHeight;
        }

        _log.DrawSelectedInk(context);

        DrawScrollbar(context, panel, (int)logTop, (int)logBottom, lines.Count);

        DrawInputWell(context, panel, inputReserve);
        if (Session.Progress.Active) {
            DrawLine(
                context,
                font,
                Session.Progress.Render(_progressClock),
                panel.X + pad,
                UiDraw.AlignInk(InputProgressSlotY(), CodeFont.LineHeight, font.InkTop, font.InkBottom),
                ColorFor(DebugLogKind.Output));
        }

        var origin = UiSnap.Point(new Vector2(panel.X + pad, UiDraw.AlignInk(InputCommandSlotY(), CodeFont.LineHeight, font.InkTop, font.InkBottom)));
        var prompt = "> ";
        var line = Session.InputLine;
        var suffix = Session.SuggestionSuffix;
        var hint = Session.SuggestionHint;
        var rest = Session.RemainingPlaceholders;
        var promptWidth = font.Measure(prompt).X;
        foreach (var (x0, x1) in ParamWashes(font, origin.X + promptWidth, line, rest)) {
            UiDraw.TextSelection(
                context,
                UiSnap.Rect(UiDraw.TextSelectSpan(x0, x1, origin.Y, CodeFont.LineHeight, font.InkTop, font.InkBottom)));
        }

        if (Session.HasSelection) {
            var sel0 = Session.SelectionStart;
            var sel1 = sel0 + Session.SelectionLength;
            var selX0 = origin.X + font.Measure(prompt + line[..sel0]).X;
            var selX1 = origin.X + font.Measure(prompt + line[..sel1]).X;
            UiDraw.TextSelection(context, UiSnap.Rect(UiDraw.TextSelectSpan(selX0, selX1, origin.Y, CodeFont.LineHeight, font.InkTop, font.InkBottom)));
        }

        DrawLine(context, font, prompt, origin.X, origin.Y, HintInk());
        var x = origin.X + promptWidth;
        foreach (var (text, required, placeholder) in Session.InputPaint) {
            var color = placeholder
                ? required ? RequiredInk() : GhostInk
                : ColorFor(DebugLogKind.Input);
            DrawLine(context, font, text, x, origin.Y, color);
            x += font.Measure(text).X;
        }

        if (suffix.Length > 0) {
            DrawLine(context, font, suffix, x, origin.Y, GhostInk);
            x += font.Measure(suffix).X;
        }

        if (rest.Count > 0) {
            var first = true;
            foreach (var param in rest) {
                if (!first || line.Length == 0 || !char.IsWhiteSpace(line[^1])) {
                    DrawLine(context, font, " ", x, origin.Y, GhostInk);
                    x += font.Measure(" ").X;
                }

                first = false;
                DrawLine(
                    context,
                    font,
                    param.Name,
                    x,
                    origin.Y,
                    param.Required ? RequiredInk() : GhostInk);
                x += font.Measure(param.Name).X;
            }
        } else if (suffix.Length > 0) {
            DrawLine(context, font, " ", x, origin.Y, GhostInk);
        } else if (hint.Length > 0) {
            DrawLine(context, font, "  → " + hint, x, origin.Y, GhostInk);
        }

        var caretOn = ((int)(_caretSeconds * 2.4) % 2) == 0;
        if (caretOn) {
            var before = prompt + line[..Session.Caret];
            var caretX = origin.X + MathF.Round(font.Measure(before).X) + 1f;
            var caret = UiSnap.Rect(UiDraw.CaretSpan(caretX, 1, origin.Y, CodeFont.LineHeight, font.InkTop, font.InkBottom));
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
        var captionFill = new Color(
            (byte)Math.Max(0, style.Background.R - 4),
            (byte)Math.Max(0, style.Background.G - 4),
            (byte)Math.Max(0, style.Background.B - 2),
            style.CaptionAlpha);
        var frame = Rgb(style.Frame, 200);
        var caption = CaptionRect();
        UiDraw.Fill(context, panel, fill);
        UiDraw.Fill(context, caption, captionFill);
        Hairline(context, panel.X + 12, caption.Bottom - 1, panel.Width - 24);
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
        var color = hot ? UiTheme.CyanSoft : HintInk();
        context.SpriteBatch.DrawString(face, mark, pos, color);
        context.SpriteBatch.DrawString(face, mark, pos + new Vector2(1f, 0f), color);
    }

    private int DrawHeader(UiContext context, CodeFont font, Rectangle panel, float pad) {
        var y = panel.Y + DebugTerminalWindow.CaptionHeight + pad;
        DrawControls(context, font, panel, pad, y);
        y += DebugTerminalChrome.ControlRowCount * CodeFont.LineHeight + 6f;
        Hairline(context, panel.X + 12, (int)y, panel.Width - 24);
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
        var pos = UiSnap.Point(new Vector2(x, y));
        context.SpriteBatch.DrawString(font.Title, title, pos, TitleInk);
        context.SpriteBatch.DrawString(font.Title, title, pos + new Vector2(1f, 0f), TitleInk);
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
            DrawLine(context, font, " : " + hint, left + keyCol, top, HintInk());
        }
    }

    private void DrawInputWell(UiContext context, Rectangle panel, float inputReserve) {
        var y = panel.Bottom - (int)inputReserve;
        var style = Session.Runtime.Style;
        var well = new Rectangle(panel.X + 1, y, panel.Width - 2, (int)inputReserve - 1);
        var fill = new Color(
            (byte)Math.Max(0, style.Background.R - 6),
            (byte)Math.Max(0, style.Background.G - 4),
            (byte)Math.Max(0, style.Background.B - 2),
            (byte)Math.Clamp(style.FillAlpha + 20, 0, 255));
        UiDraw.Fill(context, well, fill);
        Hairline(context, panel.X + 12, y, panel.Width - 24);
    }

    private float InputReserve() {
        return DebugTerminalWindow.InputWellHeight(CodeFont.LineHeight, Session.Progress.Active);
    }

    private float InputWellTop() {
        return PanelRect().Bottom - InputReserve();
    }

    private float InputProgressSlotY() {
        return InputWellTop() + DebugTerminalWindow.InputWellPad;
    }

    private float InputCommandSlotY() {
        var y = InputProgressSlotY();
        if (Session.Progress.Active) {
            y += CodeFont.LineHeight;
        }

        return y;
    }

    private void LayoutLog(out int logTop, out float pad) {
        var panel = PanelRect();
        pad = 16f;
        logTop = HeaderBottom(panel, pad);
        var inputReserve = InputReserve();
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
        var inputReserve = InputReserve();
        var logBottom = panel.Bottom - (int)inputReserve;
        var start = Math.Max(0, Session.Scrollback.Count - _visibleLines - _scrollFromBottom);
        _log.LineHeight = CodeFont.LineHeight;
        _log.Origin = new Vector2(panel.X + pad, logTop);
        _log.Bounds = new Rectangle(panel.X + (int)pad, logTop, panel.Width - (int)pad * 2 - 14, Math.Max(1, logBottom - logTop));
        _log.ViewStart = start;
        _log.MaxVisible = _visibleLines;
        _log.MeasureOverride = Font is null ? null : (text => Font.Measure(text).X);
        _log.InkOverride = Font is null ? null : () => (Font.InkTop, Font.InkBottom);
        _log.DrawOverride = Font is null
            ? null
            : (ctx, text, pos, color) => Font.Draw(ctx.SpriteBatch, text, pos, color);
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
        var y = InputCommandSlotY();
        var origin = UiSnap.Point(new Vector2(panel.X + pad, y));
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

        _scrollFromBottom += notches * UiDraw.CodeScrollWheelLines;
    }

    private void ClampScroll(int lineCount) {
        var max = Math.Max(0, lineCount - _visibleLines);
        _scrollFromBottom = Math.Clamp(_scrollFromBottom, 0, max);
    }

    private void ApplyLogBar(Point designPointer, int logTop, float pad) {
        var panel = PanelRect();
        var inputReserve = InputReserve();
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
        var style = Session.Runtime.Style;
        UiDraw.CodeScroll(
            context,
            track,
            offset,
            _visibleLines,
            lineCount,
            _logBarDragging,
            Rgb(style.Background, style.FillAlpha),
            Rgb(style.Frame, _logBarDragging ? (byte)220 : (byte)140));
    }

    private static Rectangle LogBarTrack(Rectangle panel, int logTop, int logBottom) {
        return UiDraw.CodeScrollTrack(panel, logTop, logBottom);
    }

    private Color ColorFor(DebugLogKind kind) {
        var style = Session.Runtime.Style;
        return kind switch {
            DebugLogKind.Input => Rgb(style.Input),
            DebugLogKind.Output => Rgb(style.Output),
            DebugLogKind.Error => Rgb(style.Error),
            DebugLogKind.Banner => Banner,
            DebugLogKind.Group => Rgb(DebugGroupPalette.Style(null).Ink),
            DebugLogKind.Command => Rgb(style.Command),
            _ => HelpMuted
        };
    }

    private Color RequiredInk() {
        return ColorFor(DebugLogKind.Error);
    }

    private Color HintInk() {
        var frame = Session.Runtime.Style.Frame;
        return new Color(
            (byte)Math.Min(255, frame.R + 108),
            (byte)Math.Min(255, frame.G + 108),
            (byte)Math.Min(255, frame.B + 108));
    }

    private Color RuleInk() {
        return Rgb(Session.Runtime.Style.Frame, 90);
    }

    private void Hairline(UiContext context, int x, int y, int width) {
        UiDraw.Fill(context, new Rectangle(x, y, Math.Max(0, width), 1), RuleInk());
    }

    private static Color Rgb(DebugRgb rgb, byte alpha = 255) {
        return new Color(rgb.R, rgb.G, rgb.B, alpha);
    }

    private void DrawLogLine(UiContext context, CodeFont font, DebugLogLine entry, Rectangle panel, float pad, float y) {
        var x = panel.X + pad;
        if (entry.Kind == DebugLogKind.Group) {
            var group = DebugGroupPalette.Style(entry.Text);
            var overflow = UiDraw.Overflows(Session.Scrollback.Count, _visibleLines);
            var gutter = UiDraw.CodeScrollGutter(overflow);
            var row = UiSnap.Rect(new Rectangle(
                panel.X + 1,
                (int)y,
                Math.Max(0, panel.Width - 2 - gutter),
                (int)CodeFont.LineHeight));
            UiDraw.Fill(context, row, Rgb(group.Fill, group.FillAlpha));
            DrawLine(context, font, entry.Text, x, y, Rgb(group.Ink));
            return;
        }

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

    /// <summary>
    ///     Olive plates under unedited parameter slots (camelCase names still in the line,
    ///     and trailing ghosts). A slot drops the wash as soon as the player types a real value.
    /// </summary>
    private List<(float X0, float X1)> ParamWashes(
        CodeFont font,
        float x,
        string line,
        IReadOnlyList<DebugCommandParam> rest) {
        var washes = new List<(float X0, float X1)>();
        foreach (var (text, _, placeholder) in Session.InputPaint) {
            var width = font.Measure(text).X;
            if (placeholder && width > 0.5f) {
                washes.Add((x, x + width));
            }

            x += width;
        }

        if (Session.SuggestionSuffix.Length > 0) {
            x += font.Measure(Session.SuggestionSuffix).X;
        }

        if (rest.Count == 0) {
            return washes;
        }

        var first = true;
        foreach (var param in rest) {
            if (!first || line.Length == 0 || !char.IsWhiteSpace(line[^1])) {
                x += font.Measure(" ").X;
            }

            first = false;
            var width = font.Measure(param.Name).X;
            if (width > 0.5f) {
                washes.Add((x, x + width));
            }

            x += width;
        }

        return washes;
    }
}
#endif
