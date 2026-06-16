using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using T1InvRec.Data.Input;
using T1InvRec.Data.Text;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Core;

/// <summary>
///     Mouse highlight + frozen copy/select chords over a block of laid-out lines.
/// </summary>
public sealed class UiTextPick {
    private readonly TextEditPoller _poller = new();
    private readonly UiScrollBar _bar = new();
    private bool _dragging;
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

    public bool BarDragging => _bar.Dragging;

    public UiDraw.ScrollChrome ScrollChrome {
        get => _bar.Chrome;
        set => _bar.Chrome = value;
    }

    public Rectangle? ScrollTrackBounds { get; set; }

    /// <summary>Extra hit area for the wheel (chat plate, including the composer).</summary>
    public Rectangle WheelBounds { get; set; }

    public int WheelStep {
        get => _bar.WheelStep;
        set => _bar.WheelStep = value;
    }

    public bool ShowScrollBar { get; set; } = true;

    public Func<string, float>? MeasureOverride { get; set; }

    /// <summary>
    ///     Draw a slice (selected glyphs). Terminal log supplies Source Code Pro;
    ///     chat uses the player typeface when this is null.
    /// </summary>
    public Action<UiContext, string, Vector2, Color>? DrawOverride { get; set; }

    /// <summary>
    ///     Ink top/bottom relative to a line origin. Terminal log supplies Source Code Pro;
    ///     chat uses the player typeface when this is null.
    /// </summary>
    public Func<(float Top, float Bottom)>? InkOverride { get; set; }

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
            _bar.ApplyWheel = false;
            _bar.Track = ScrollTrackBounds ?? UiDraw.ScrollTrack(Bounds);
            _scrollBarTrack = _bar.Track;
            ViewStart = _bar.Update(ViewStart, MaxVisible, Doc.Lines.Count, input, previous);

            var overLog = Bounds.Contains(input.DesignPosition)
                || _bar.Track.Contains(input.DesignPosition)
                || (WheelBounds.Width > 0 && WheelBounds.Contains(input.DesignPosition));
            if (_bar.Dragging || overLog) {
                var wheel = UiNav.WheelSteps(input) * Math.Max(1, WheelStep);
                if (wheel != 0 && UiDraw.Overflows(Doc.Lines.Count, MaxVisible)) {
                    ViewStart = Math.Clamp(ViewStart + wheel, 0, Math.Max(0, Doc.Lines.Count - MaxVisible));
                }

                if (_bar.Dragging) {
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
        InkOf(context, out var inkTop, out var inkBottom);
        EachVisibleSlice(context, (_, x0, x1, drawY) => {
            UiDraw.TextSelection(context, UiDraw.TextSelectSpan(x0, x1, drawY, LineHeight, inkTop, inkBottom));
        });
    }

    /// <summary>Selection is a wash only. Redrawing glyphs doubled emoji and made a halo.</summary>
    public void DrawSelectedInk(UiContext context) {
        _ = context;
    }

    public void DrawLines(UiContext context, Color color) {
        DrawLines(context, i => [new UiGlyphRun(Doc.Line(i), color)]);
    }

    public void DrawLines(UiContext context, Func<int, IReadOnlyList<UiGlyphRun>> painter) {
        DrawHighlights(context);
        InkOf(context, out var inkTop, out var inkBottom);
        var last = Math.Min(Doc.Lines.Count, ViewStart + MaxVisible);
        for (var i = ViewStart; i < last; i++) {
            var slotY = Origin.Y + (i - ViewStart) * LineHeight;
            var drawY = UiDraw.AlignInk(slotY, LineHeight, inkTop, inkBottom);
            var x = Origin.X;
            foreach (var run in painter(i)) {
                if (string.IsNullOrEmpty(run.Text)) {
                    continue;
                }

                DrawSlice(context, run.Text, new Vector2(x, drawY), run.Color);
                x += MeasurePrefix(context, run.Text);
            }
        }

        DrawSelectedInk(context);

        if (ShowScrollBar && Bounds.Width > 0 && Bounds.Height > 0) {
            _bar.Track = ScrollTrackBounds ?? UiDraw.ScrollTrack(Bounds);
            _bar.Draw(context, ViewStart, MaxVisible, Doc.Lines.Count);
        }
    }

    private void DrawSlice(UiContext context, string text, Vector2 pos, Color color) {
        if (DrawOverride is not null) {
            DrawOverride(context, text, pos, color);
            return;
        }

        UiDraw.Text(context, text, pos, color, Scale);
    }

    private void EachVisibleSlice(UiContext context, Action<string, float, float, float> visit) {
        if (!Doc.HasSelection || Doc.Lines.Count == 0) {
            return;
        }

        InkOf(context, out var inkTop, out var inkBottom);
        var (from, to) = Doc.Ordered();
        var last = Math.Min(Doc.Lines.Count, ViewStart + MaxVisible);
        for (var i = Math.Max(from.Line, ViewStart); i <= to.Line && i < last; i++) {
            var text = Doc.Line(i);
            var startCol = i == from.Line ? from.Col : 0;
            var endCol = i == to.Line ? to.Col : text.Length;
            startCol = Utf8Text.AlignDown(text, startCol);
            endCol = Utf8Text.AlignEnd(text, endCol);
            startCol = Math.Clamp(startCol, 0, text.Length);
            endCol = Math.Clamp(endCol, 0, text.Length);
            if (endCol <= startCol) {
                continue;
            }

            var slotY = Origin.Y + (i - ViewStart) * LineHeight;
            var drawY = UiDraw.AlignInk(slotY, LineHeight, inkTop, inkBottom);
            var x0 = Origin.X + MeasurePrefix(context, text[..startCol]);
            var x1 = Origin.X + MeasurePrefix(context, text[..endCol]);
            visit(text[startCol..endCol], x0, x1, drawY);
        }
    }

    private float MeasurePrefix(UiContext context, string text) {
        return MeasureOverride?.Invoke(text) ?? UiDraw.Measure(context, text, Scale).X;
    }

    private void InkOf(UiContext context, out float top, out float bottom) {
        if (InkOverride is not null) {
            (top, bottom) = InkOverride();
            return;
        }

        if (context.Typeface is not null) {
            var sample = Doc.Lines.Count == 0
                ? ""
                : Doc.Line(Math.Clamp(ViewStart, 0, Doc.Lines.Count - 1));
            context.Typeface.InkVertical(Scale, sample, out top, out bottom);
            return;
        }

        top = 0f;
        bottom = LineHeight;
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
        var i = 0;
        while (i < text.Length) {
            var next = Utf8Text.Advance(text, i);
            var width = measure(text[..next]);
            if (width <= localX) {
                best = next;
                i = next;
                continue;
            }

            var prev = i == 0 ? 0f : measure(text[..i]);
            return localX - prev < width - localX ? i : next;
        }

        return best;
    }
}
