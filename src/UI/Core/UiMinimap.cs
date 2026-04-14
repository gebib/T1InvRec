using Microsoft.Xna.Framework;
using T1InvRec.Data.Menus;

namespace T1InvRec.UI.Core;

/// <summary>
///     Start-position minimap: numbered seats and the occupant's slot color.
/// </summary>
public static class UiMinimap {
    public static void DrawSeats(UiContext context, Rectangle bounds, int slotCount, IReadOnlyList<(int Position, int ColorIndex)> seats) {
        var n = Math.Clamp(slotCount, 1, 8);
        var cols = Math.Min(4, n);
        var rows = (n + cols - 1) / cols;
        var pad = 10;
        var cellW = Math.Max(36, (bounds.Width - pad * 2) / cols);
        var cellH = Math.Max(26, (bounds.Height - pad * 2) / rows);
        var mark = Math.Min(22, Math.Min(cellW - 22, cellH - 4));
        for (var i = 0; i < n; i++) {
            var x = bounds.X + pad + (i % cols) * cellW;
            var y = bounds.Y + pad + (i / cols) * cellH;
            var position = i + 1;
            if (TrySeat(seats, position, out var colorIndex)) {
                var (r, g, b) = SlotPalette.Hex[Math.Clamp(colorIndex, 0, SlotPalette.Count - 1)];
                UiDraw.Fill(context, new Rectangle(x, y, mark, mark), new Color(r, g, b));
                UiDraw.Text(context, position.ToString(System.Globalization.CultureInfo.InvariantCulture), new Vector2(x + mark + 6, y + Math.Max(0, (mark - 14) / 2)), UiTheme.Text, UiType.Small);
            } else {
                UiDraw.Text(context, "?", new Vector2(x + 4, y + 2), UiTheme.Orange, UiType.Label);
            }
        }
    }

    private static bool TrySeat(IReadOnlyList<(int Position, int ColorIndex)> seats, int position, out int colorIndex) {
        foreach (var seat in seats) {
            if (seat.Position == position) {
                colorIndex = seat.ColorIndex;
                return true;
            }
        }

        colorIndex = 0;
        return false;
    }
}
