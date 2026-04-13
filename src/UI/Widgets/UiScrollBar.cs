using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Widgets;

/// <summary>
///     Click-and-drag vertical overflow bar. One instance per list so a drag can leave the track.
/// </summary>
public sealed class UiScrollBar {
    private bool _dragging;
    private int _grabY;

    public Rectangle Track { get; set; }

    public bool Dragging => _dragging;

    public bool Hot { get; private set; }

    public bool Busy => _dragging || Hot;

    public int Update(int offset, int visible, int count, UiInputSnapshot input, UiInputSnapshot previous) {
        Hot = count > visible && visible > 0 && input.PointerLive && Track.Contains(input.DesignPosition);
        offset = UiDraw.ScrollByPointer(
            Track,
            offset,
            visible,
            count,
            input.DesignPosition,
            input.PointerLive,
            input.PrimaryDown,
            input.PrimaryPressed(previous),
            ref _dragging,
            ref _grabY);
        if ((!Hot && !_dragging) || count <= visible) {
            return offset;
        }

        var wheel = -UiNav.Notches(input.WheelDelta);
        if (wheel == 0) {
            wheel = UiNav.Notches(input.HorizontalWheelDelta);
        }

        if (wheel == 0) {
            return offset;
        }

        return Math.Clamp(offset + wheel, 0, Math.Max(0, count - visible));
    }

    public void Draw(UiContext context, int offset, int visible, int count) {
        UiDraw.VScroll(context, Track, offset, visible, count, _dragging || Hot);
    }
}
