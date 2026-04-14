using Microsoft.Xna.Framework;

namespace T1InvRec.UI.Core;

public enum UiNavDir {
    Left,
    Right,
    Up,
    Down
}

/// <summary>
///     Picks the nearest focusable control in a compass direction (TV-style menu movement).
/// </summary>
public static class UiSpatialNav {
    public static int? Nearest(IReadOnlyList<IUiFocusTarget> items, int current, UiNavDir dir, object? skipScope = null) {
        if (current < 0 || current >= items.Count) {
            return First(items);
        }

        var from = items[current].FocusBounds;
        var fromC = Center(from);
        int? best = null;
        var bestScore = float.MaxValue;
        for (var i = 0; i < items.Count; i++) {
            if (i == current || !items[i].CanFocus || SameScope(items[i], skipScope)) {
                continue;
            }

            var to = items[i].FocusBounds;
            if (!InDirection(from, fromC, to, dir)) {
                continue;
            }

            var score = Score(from, fromC, to, dir);
            if (score < bestScore) {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }

    /// <summary>
    ///     When nothing lies further in <paramref name="dir"/>, pick the item on the opposite edge
    ///     (same column/row if possible) so selection can loop.
    /// </summary>
    public static int? Wrap(IReadOnlyList<IUiFocusTarget> items, int current, UiNavDir dir, object? skipScope = null) {
        if (current < 0 || current >= items.Count) {
            return First(items);
        }

        var fromC = Center(items[current].FocusBounds);
        int? best = null;
        var bestScore = float.MaxValue;
        for (var i = 0; i < items.Count; i++) {
            if (i == current || !items[i].CanFocus || SameScope(items[i], skipScope)) {
                continue;
            }

            var to = items[i].FocusBounds;
            var toC = Center(to);
            var primary = dir switch {
                UiNavDir.Down => toC.Y,
                UiNavDir.Up => -toC.Y,
                UiNavDir.Right => toC.X,
                UiNavDir.Left => -toC.X,
                _ => 0f
            };
            var cross = dir is UiNavDir.Left or UiNavDir.Right
                ? Math.Abs(toC.Y - fromC.Y)
                : Math.Abs(toC.X - fromC.X);
            var aligned = dir is UiNavDir.Left or UiNavDir.Right
                ? items[current].FocusBounds.Top < to.Bottom && items[current].FocusBounds.Bottom > to.Top
                : items[current].FocusBounds.Left < to.Right && items[current].FocusBounds.Right > to.Left;
            var score = primary * 40f + cross * cross;
            if (aligned) {
                score *= 0.2f;
            }

            if (score < bestScore) {
                bestScore = score;
                best = i;
            }
        }

        return best;
    }

    public static int? NearestOrWrap(IReadOnlyList<IUiFocusTarget> items, int current, UiNavDir dir, object? skipScope = null) {
        return Nearest(items, current, dir, skipScope) ?? Wrap(items, current, dir, skipScope);
    }

    public static bool SameScope(IUiFocusTarget item, object? scope) {
        return scope is not null && ReferenceEquals(item.WheelScope, scope);
    }

    public static int? First(IReadOnlyList<IUiFocusTarget> items) {
        for (var i = 0; i < items.Count; i++) {
            if (items[i].CanFocus) {
                return i;
            }
        }

        return null;
    }

    public static int? AtPoint(IReadOnlyList<IUiFocusTarget> items, Point point) {
        var best = -1;
        var bestArea = int.MaxValue;
        for (var i = 0; i < items.Count; i++) {
            if (!items[i].CanFocus || !items[i].FocusBounds.Contains(point)) {
                continue;
            }

            var area = Math.Max(1, items[i].FocusBounds.Width * items[i].FocusBounds.Height);
            if (area < bestArea) {
                bestArea = area;
                best = i;
            }
        }

        return best >= 0 ? best : null;
    }

    private static bool InDirection(Rectangle from, Vector2 fromC, Rectangle to, UiNavDir dir) {
        var toC = Center(to);
        return dir switch {
            UiNavDir.Right => toC.X > fromC.X + 2 && to.Left >= from.Left - 8,
            UiNavDir.Left => toC.X < fromC.X - 2 && to.Right <= from.Right + 8,
            UiNavDir.Down => toC.Y > fromC.Y + 2 && to.Top >= from.Top - 8,
            UiNavDir.Up => toC.Y < fromC.Y - 2 && to.Bottom <= from.Bottom + 8,
            _ => false
        };
    }

    private static float Score(Rectangle from, Vector2 fromC, Rectangle to, UiNavDir dir) {
        var toC = Center(to);
        var dx = toC.X - fromC.X;
        var dy = toC.Y - fromC.Y;
        var primary = dir is UiNavDir.Left or UiNavDir.Right ? Math.Abs(dx) : Math.Abs(dy);
        var cross = dir is UiNavDir.Left or UiNavDir.Right ? Math.Abs(dy) : Math.Abs(dx);
        var aligned = dir is UiNavDir.Left or UiNavDir.Right
            ? from.Top < to.Bottom && from.Bottom > to.Top
            : from.Left < to.Right && from.Right > to.Left;
        var score = primary * primary + cross * cross * 4f;
        return aligned ? score * 0.2f : score;
    }

    private static Vector2 Center(Rectangle r) {
        return new Vector2(r.X + r.Width * 0.5f, r.Y + r.Height * 0.5f);
    }
}
