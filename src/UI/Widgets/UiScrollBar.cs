using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Drop-in vertical overflow bar. Hidden when content fits.
///     Menu lists use the default chrome; chat / debug terminal set <see cref="Chrome"/> to Code.
/// </summary>
public sealed class UiScrollBar {
    private bool _dragging;
    private int _grabY;

    public Rectangle Track { get; set; }

    public UiDraw.ScrollChrome Chrome { get; set; } = UiDraw.ScrollChrome.Menu;

    public int WheelStep { get; set; } = 1;

    /// <summary>When false, the host (e.g. a text log) owns wheel over the content region.</summary>
    public bool ApplyWheel { get; set; } = true;

    public Color? TrackFill { get; set; }

    public Color? ThumbFill { get; set; }

    public bool Dragging => _dragging;

    public bool Hot { get; private set; }

    public bool Busy => _dragging || Hot;

    public bool Overflows { get; private set; }

    public int Update(int offset, int visible, int count, UiInputSnapshot input, UiInputSnapshot previous) {
        Overflows = UiDraw.Overflows(count, visible);
        if (!Overflows) {
            _dragging = false;
            Hot = false;
            return 0;
        }

        var over = Track.Width > 0 && Track.Contains(input.DesignPosition);
        var live = input.PointerLive || over || _dragging;
        Hot = live && over;
        offset = UiDraw.ScrollByPointer(
            Track,
            offset,
            visible,
            count,
            input.DesignPosition,
            live,
            input.PrimaryDown,
            input.PrimaryPressed(previous),
            ref _dragging,
            ref _grabY);
        if (!ApplyWheel || (!Hot && !_dragging)) {
            return offset;
        }

        var wheel = UiNav.WheelSteps(input) * Math.Max(1, WheelStep);
        return wheel == 0
            ? offset
            : Math.Clamp(offset + wheel, 0, Math.Max(0, count - visible));
    }

    public void Draw(UiContext context, int offset, int visible, int count) {
        if (Chrome == UiDraw.ScrollChrome.Code) {
            UiDraw.CodeScroll(context, Track, offset, visible, count, _dragging, TrackFill, ThumbFill);
            return;
        }

        UiDraw.VScroll(context, Track, offset, visible, count, _dragging || Hot);
    }
}
