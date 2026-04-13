using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;

namespace T1InvRec.UI.Core;

/// <summary>
///     Mouse highlight + frozen copy/select chords over a block of laid-out lines.
/// </summary>
public sealed class UiTextPick {
    private readonly TextEditPoller _poller = new();
    private bool _dragging;
    private bool _barDragging;
    private int _barGrabY;
    private int _clickCount;
    private float _lastClickTime = -1f;
    private Point _lastClickPos;
    private float _lastTime = -1f;
    private Rectangle _scrollBarTrack;

    public TextPickDocument Doc { get; } = new();

    public Rectangle Bounds { get; set; }

    public Vector2 Origin { get; set; }

    public float LineHeight { get; set; } = UiType.ReferenceSize * UiType.LineHeightEm;

    public float Scale { get; set; } = 1f;

    public int MaxVisible { get; set; } = 32;

    public int ViewStart { get; set; }

    public bool Hovered { get; private set; }

    public int HoverLine { get; private set; } = -1;

    public bool HasSelection => Doc.HasSelection;

    public Func<string, float>? MeasureOverride { get; set; }

    public void SetLines(IEnumerable<string> lines) {
        Doc.SetLines(lines.ToList());
    }

    public void BindChat(IReadOnlyList<string> lines, Vector2 origin, int maxLines, float scale, int width = 580) {
        Origin = origin;
        LineHeight = lines.Count == 0
            ? UiTypeface.LineBox(scale)
            : UiTypeface.LineBox(scale, string.Join('\n', lines));
        Scale = scale;
        MaxVisible = maxLines;
        ViewStart = 0;
        var row = (int)MathF.Round(LineHeight);
        Bounds = new Rectangle((int)origin.X, (int)origin.Y, width, maxLines * row);
        SetLines(lines);
    }

    public void Update(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        var measure = MeasureOverride ?? (text => UiDraw.Measure(context, text, Scale).X);
        if (Bounds.Width > 0) {
            _scrollBarTrack = UiDraw.ScrollTrack(Bounds);
            ViewStart = UiDraw.ScrollByPointer(
                _scrollBarTrack,
                ViewStart,
                MaxVisible,
                Doc.Lines.Count,
                input.DesignPosition,
                input.PointerLive,
                input.PrimaryDown,
                input.PrimaryPressed(previous),
                ref _barDragging,
                ref _barGrabY);
            if (_barDragging || (input.PointerLive && _scrollBarTrack.Contains(input.DesignPosition))) {
                var wheel = -UiNav.Notches(input.WheelDelta);
                if (wheel == 0) {
                    wheel = UiNav.Notches(input.HorizontalWheelDelta);
                }

                if (wheel != 0 && Doc.Lines.Count > MaxVisible) {
                    ViewStart = Math.Clamp(ViewStart + wheel, 0, Math.Max(0, Doc.Lines.Count - MaxVisible));
                }

                if (_barDragging) {
                    return;
                }
            }
        }

        Update(
            context.MenuTime,
            input.DesignPosition,
            input.PrimaryDown,
            input.PrimaryPressed(previous),
            input.DoubleClick,
            measure);
    }

    public void Update(
        float time,
        Point pointer,
        bool primaryDown,
        bool primaryPressed,
        bool doubleClick,
        Func<string, float> measure) {
        Hit(pointer, measure, out var line, out var col, out var onGlyph);
        Hovered = onGlyph;
        HoverLine = onGlyph ? line : -1;
        if (Hovered || _dragging) {
            UiCursor.RequestText();
        }

        var shift = DeviceInput.Keyboard().IsKeyDown(Keys.LeftShift) || DeviceInput.Keyboard().IsKeyDown(Keys.RightShift);
        if (onGlyph && primaryPressed) {
            var dist = Math.Abs(pointer.X - _lastClickPos.X) + Math.Abs(pointer.Y - _lastClickPos.Y);
            if (doubleClick || (_lastClickTime >= 0 && time - _lastClickTime <= 0.4f && dist <= 16)) {
                _clickCount = Math.Min(3, _clickCount + 1);
            } else {
                _clickCount = 1;
            }

            _lastClickTime = time;
            _lastClickPos = pointer;
            if (_clickCount >= 3) {
                Doc.SelectLine(line);
                _dragging = false;
            } else if (_clickCount == 2) {
                Doc.SelectWord(line, col);
                _dragging = false;
            } else {
                Doc.SetCaret(line, col, shift && Doc.Armed);
                _dragging = true;
            }
        } else if (_dragging && primaryDown) {
            if (line >= 0) {
                Doc.SetCaret(line, col, extend: true);
            }
        } else if (!primaryDown) {
            _dragging = false;
        }

        if (primaryPressed && !onGlyph && !Bounds.Contains(pointer)) {
            Doc.ClearSelection();
        }

        var dt = _lastTime < 0 ? 0f : Math.Max(0f, time - _lastTime);
        _lastTime = time;
        var keys = DeviceInput.Keyboard();
        var names = keys.GetPressedKeys().Select(k => k.ToString()).ToArray();
        var ctrl = keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl);
        var alt = keys.IsKeyDown(Keys.LeftAlt) || keys.IsKeyDown(Keys.RightAlt);
        var keyShift = keys.IsKeyDown(Keys.LeftShift) || keys.IsKeyDown(Keys.RightShift);
        foreach (var action in _poller.Poll(names, ctrl, keyShift, alt, dt)) {
            TryApply(action);
        }
    }

    public bool TryApply(TextEditAction action) {
        if (action is TextEditAction.Copy) {
            return Doc.TryApply(action, HoverLine);
        }

        if (action is TextEditAction.SelectAll) {
            if (Doc.Armed || Hovered || Doc.HasSelection) {
                return Doc.TryApply(action);
            }

            return false;
        }

        if (!Doc.Armed) {
            return false;
        }

        return action is TextEditAction.Cut or TextEditAction.Paste or TextEditAction.Backspace
            or TextEditAction.Delete or TextEditAction.DeleteWordBack or TextEditAction.DeleteWordForward
            or TextEditAction.Undo or TextEditAction.Redo
            ? false
            : Doc.TryApply(action, HoverLine);
    }

    public void DrawHighlights(UiContext context) {
        if (!Doc.HasSelection || Doc.Lines.Count == 0) {
            return;
        }

        var (from, to) = Doc.Ordered();
        var last = Math.Min(Doc.Lines.Count, ViewStart + MaxVisible);
        for (var i = Math.Max(from.Line, ViewStart); i <= to.Line && i < last; i++) {
            var text = Doc.Line(i);
            var startCol = i == from.Line ? from.Col : 0;
            var endCol = i == to.Line ? to.Col : text.Length;
            startCol = Math.Clamp(startCol, 0, text.Length);
            endCol = Math.Clamp(endCol, 0, text.Length);
            if (endCol <= startCol) {
                continue;
            }

            var y = Origin.Y + (i - ViewStart) * LineHeight;
            var x0 = Origin.X + MeasurePrefix(context, text[..startCol]);
            var x1 = Origin.X + MeasurePrefix(context, text[..endCol]);
            var rect = new Rectangle(
                (int)MathF.Round(Math.Min(x0, x1)),
                (int)MathF.Round(y),
                Math.Max(2, (int)MathF.Round(Math.Abs(x1 - x0))),
                Math.Max(2, (int)LineHeight - 2));
            UiDraw.Fill(context, rect, UiTheme.OrangeGlow);
        }
    }

    public void DrawLines(UiContext context, Color color) {
        DrawHighlights(context);
        var last = Math.Min(Doc.Lines.Count, ViewStart + MaxVisible);
        for (var i = ViewStart; i < last; i++) {
            var y = Origin.Y + (i - ViewStart) * LineHeight;
            UiDraw.Text(context, Doc.Line(i), new Vector2(Origin.X, y), color, Scale);
        }

        if (Bounds.Width > 0 && Bounds.Height > 0) {
            _scrollBarTrack = UiDraw.ScrollTrack(Bounds);
            UiDraw.VScroll(context, _scrollBarTrack, ViewStart, MaxVisible, Doc.Lines.Count, _barDragging);
        }
    }

    private float MeasurePrefix(UiContext context, string text) {
        return MeasureOverride?.Invoke(text) ?? UiDraw.Measure(context, text, Scale).X;
    }

    private void Hit(Point pointer, Func<string, float> measure, out int line, out int col, out bool onGlyph) {
        line = -1;
        col = 0;
        onGlyph = false;
        if (Doc.Lines.Count == 0) {
            return;
        }

        var localY = pointer.Y - Origin.Y;
        if (localY < 0 || pointer.X < Origin.X) {
            if (Bounds.Contains(pointer) && _dragging) {
                line = ViewStart;
                col = 0;
            }

            return;
        }

        var row = (int)(localY / Math.Max(1f, LineHeight));
        line = ViewStart + row;
        if (line < ViewStart || line >= Math.Min(Doc.Lines.Count, ViewStart + MaxVisible)) {
            if (_dragging && Bounds.Contains(pointer)) {
                line = Math.Clamp(line, ViewStart, Math.Max(ViewStart, Math.Min(Doc.Lines.Count, ViewStart + MaxVisible) - 1));
            } else {
                line = -1;
                return;
            }
        }

        var text = Doc.Line(line);
        var width = measure(text);
        var glyphBounds = new Rectangle((int)Origin.X, (int)(Origin.Y + (line - ViewStart) * LineHeight), Math.Max(4, (int)MathF.Ceiling(width)), (int)LineHeight);
        onGlyph = glyphBounds.Contains(pointer) || (_dragging && Bounds.Contains(pointer));
        col = ColumnAt(text, pointer.X - Origin.X, measure);
    }

    private static int ColumnAt(string text, float localX, Func<string, float> measure) {
        if (localX <= 0 || text.Length == 0) {
            return 0;
        }

        var best = 0;
        for (var i = 1; i <= text.Length; i++) {
            var width = measure(text[..i]);
            if (width <= localX) {
                best = i;
            } else {
                var prev = measure(text[..(i - 1)]);
                return localX - prev < width - localX ? i - 1 : i;
            }
        }

        return best;
    }
}
