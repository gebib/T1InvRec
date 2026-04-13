using Microsoft.Xna.Framework;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Core;

/// <summary>
///     Grow controls to their translated text and keep the designed gaps so neighbors never overlap.
/// </summary>
public static class UiFit {
    public const int MenuPadX = 20;
    public const int CompactPadX = 16;
    public const int ValuePadX = 16;
    public const int LabelGap = 12;
    public const int LockedExtra = 36;

    public static int ContentWidth(int minWidth, int textWidth, int padX, int extra = 0) {
        return Math.Max(Math.Max(1, minWidth), textWidth + padX * 2 + extra);
    }

    public static int Gap(Rectangle left, Rectangle right) {
        return right.X - left.Right;
    }

    public static Rectangle[] PackRow(IReadOnlyList<Rectangle> slots, IReadOnlyList<int> widths) {
        var dest = new Rectangle[slots.Count];
        if (slots.Count == 0) {
            return dest;
        }

        var x = slots[0].X;
        for (var i = 0; i < slots.Count; i++) {
            var height = slots[i].Height;
            var y = slots[i].Y;
            dest[i] = new Rectangle(x, y, widths[i], height);
            if (i + 1 < slots.Count) {
                x += widths[i] + Gap(slots[i], slots[i + 1]);
            }
        }

        return dest;
    }

    public static Rectangle FitInSlot(Rectangle slot, int width) {
        var w = Math.Max(1, width);
        return new Rectangle(slot.X + (slot.Width - w) / 2, slot.Y, w, slot.Height);
    }

    public static float ButtonScale(UiButtonStyle style) {
        return style == UiButtonStyle.Compact ? UiType.Body : UiType.Label;
    }

    public static int ButtonPadX(UiButtonStyle style) {
        return style == UiButtonStyle.Compact ? CompactPadX : MenuPadX;
    }

    public static int ButtonWidth(UiContext context, UiButton button) {
        var min = button.FitSlot.Width;
        if (string.IsNullOrEmpty(button.Text)) {
            return Math.Max(1, min);
        }

        var text = (int)MathF.Ceiling(UiDraw.Measure(context, button.Text, ButtonScale(button.Style)).X);
        var extra = button.Locked ? LockedExtra : 0;
        return ContentWidth(min, text, ButtonPadX(button.Style), extra);
    }

    public static void Apply(UiContext context, params UiButton[] buttons) {
        Apply(context, (IReadOnlyList<UiButton>)buttons);
    }

    public static void Apply(UiContext context, IReadOnlyList<UiButton> buttons) {
        var visible = new List<UiButton>();
        foreach (var button in buttons) {
            if (button.Visible) {
                visible.Add(button);
            }
        }

        if (visible.Count == 0) {
            return;
        }

        var rows = visible
            .GroupBy(b => b.FitSlot.Y)
            .OrderBy(g => g.Key);
        foreach (var row in rows) {
            var items = row.OrderBy(b => b.FitSlot.X).ToArray();
            if (items.Length == 1) {
                var button = items[0];
                button.Bounds = FitInSlot(button.FitSlot, ButtonWidth(context, button));
                continue;
            }

            var slots = items.Select(b => b.FitSlot).ToArray();
            var widths = items.Select(b => ButtonWidth(context, b)).ToArray();
            var packed = PackRow(slots, widths);
            for (var i = 0; i < items.Length; i++) {
                items[i].Bounds = packed[i];
            }
        }
    }

    public static Rectangle CycleValueRect(
        UiContext context,
        Rectangle bounds,
        string label,
        bool labelAbove,
        string value) {
        var needed = (int)MathF.Ceiling(UiDraw.Measure(context, value, UiType.Small).X) + ValuePadX * 2;
        if (labelAbove || string.IsNullOrEmpty(label)) {
            var width = Math.Max(bounds.Width, needed);
            return new Rectangle(bounds.X, bounds.Y, width, bounds.Height);
        }

        var labelW = (int)MathF.Ceiling(UiDraw.Measure(context, label, UiType.Body).X);
        var minValue = Math.Min(280, bounds.Width);
        var valueW = Math.Max(minValue, needed);
        var valueX = bounds.Right - valueW;
        var labelRight = bounds.X + labelW;
        if (valueX < labelRight + LabelGap) {
            valueX = labelRight + LabelGap;
        }

        return new Rectangle(valueX, bounds.Y, valueW, bounds.Height);
    }
}
