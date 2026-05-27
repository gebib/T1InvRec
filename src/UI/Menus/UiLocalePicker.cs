using Microsoft.Xna.Framework;
using T1InvRec.Data.Localization;
using T1InvRec.UI.Core;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.Menus;

/// <summary>
///     Language dropdown under the header flag. Drawn on the overlay layer so it sits above screen widgets
///     and is clamped to the 1920×1080 plate.
/// </summary>
public sealed class UiLocalePicker {
    public const int RowHeight = 36;
    public const int PadX = 10;
    public const int FlagTextGap = 10;
    public const int PadRight = 14;
    public const int PlatePad = 8;

    private int _highlight;
    private Point _lastPointer;
    private bool _pointerPrimed;
    private bool _pressed;

    public static UiLocalePicker? Open { get; private set; }

    public bool IsOpen => ReferenceEquals(Open, this);

    public event Action<string>? Selected;

    public static void CloseOpen() {
        Open = null;
    }

    public void Toggle() {
        if (IsOpen) {
            CloseOpen();
            return;
        }

        UiCycleField.CloseOpen();
        Open = this;
        _highlight = CurrentIndex();
        _pointerPrimed = false;
        _pressed = false;
    }

    public void ApplyWheel(int steps) {
        if (steps == 0 || LocaleCatalog.All.Count == 0) {
            return;
        }

        var index = UiNav.WrapIndex(CurrentIndex(), LocaleCatalog.All.Count, steps);
        if (index == CurrentIndex()) {
            return;
        }

        Selected?.Invoke(LocaleCatalog.All[index].Code);
    }

    public bool UpdateOpen(UiContext context, UiInputSnapshot input, UiInputSnapshot previous) {
        if (!IsOpen) {
            return false;
        }

        var list = ListBounds(context);
        var button = MenuChrome.GlobeBounds;
        var moved = !_pointerPrimed || UiNav.PointerMoved(input, previous);
        _lastPointer = input.DesignPosition;
        _pointerPrimed = true;
        var listDelta = UiNav.ListSteps(input, previous);
        if (moved && UiNav.PointerSelects(input, previous)) {
            for (var i = 0; i < LocaleCatalog.All.Count; i++) {
                if (RowBounds(list, i).Contains(input.DesignPosition)) {
                    _highlight = i;
                    break;
                }
            }
        }

        if (listDelta != 0) {
            _highlight = UiNav.WrapIndex(_highlight, LocaleCatalog.All.Count, listDelta);
        } else if (input.HomePressed(previous)) {
            _highlight = 0;
        } else if (input.EndPressed(previous)) {
            _highlight = LocaleCatalog.All.Count - 1;
        }

        if (input.ActivatePressed(previous)) {
            Commit(_highlight);
            return true;
        }

        if (input.PrimaryPressed(previous)) {
            if (button.Contains(input.DesignPosition)) {
                CloseOpen();
                return true;
            }

            for (var i = 0; i < LocaleCatalog.All.Count; i++) {
                if (!RowBounds(list, i).Contains(input.DesignPosition)) {
                    continue;
                }

                Commit(i);
                return true;
            }

            CloseOpen();
            return true;
        }

        if (input.LeftPressed(previous) || input.RightPressed(previous)) {
            CloseOpen();
            return true;
        }

        _pressed = input.ConfirmDown
                   || (input.PrimaryDown && RowBounds(list, _highlight).Contains(input.DesignPosition));
        if (list.Contains(input.DesignPosition)) {
            context?.PlayHoverSfx((this, _highlight));
        }

        return true;
    }

    public void DrawOpen(UiContext context) {
        if (!IsOpen) {
            return;
        }

        var list = ListBounds(context);
        UiMenuFrame.Panel(context, list);
        for (var i = 0; i < LocaleCatalog.All.Count; i++) {
            var row = RowBounds(list, i);
            var hover = i == _highlight;
            var state = UiControlTint.Resolve(locked: false, disabled: false, hover && _pressed, hover);
            UiMenuFrame.Button(context, row, state);

            var locale = LocaleCatalog.All[i];
            var flagSlot = new Rectangle(
                row.X + PadX,
                row.Y + (row.Height - UiLocaleFlag.Height) / 2,
                UiLocaleFlag.Width,
                UiLocaleFlag.Height);
            UiLocaleFlag.Draw(context, locale.Code, flagSlot);
            var color = hover ? UiTheme.CyanSoft : UiTheme.Text;
            var textSize = UiDraw.Measure(context, locale.NativeName, UiType.Small);
            var textY = row.Y + (row.Height - textSize.Y) / 2f;
            UiDraw.Text(context, locale.NativeName, new Vector2(flagSlot.Right + FlagTextGap, textY), color, UiType.Small);
        }
    }

    /// <summary>Dropdown rectangle, right-aligned with the flag button and clamped to the design plate.</summary>
    public static Rectangle ListBounds(UiContext? context = null) {
        var globe = MenuChrome.GlobeBounds;
        var width = MeasureListWidth(context);
        var height = LocaleCatalog.All.Count * RowHeight;
        var maxBottom = UiContext.DesignHeight - UiTheme.FooterHeight - PlatePad;
        var x = globe.Right - width;
        var y = globe.Bottom + 4;
        if (y + height > maxBottom) {
            y = globe.Y - 4 - height;
        }

        x = Math.Clamp(x, PlatePad, UiContext.DesignWidth - PlatePad - width);
        y = Math.Clamp(y, PlatePad, Math.Max(PlatePad, maxBottom - height));
        return new Rectangle(x, y, width, height);
    }

    /// <summary>Wide enough for the longest native name (Ukrainian) plus the flag column.</summary>
    public static int MeasureListWidth(UiContext? context) {
        var text = 0f;
        foreach (var locale in LocaleCatalog.All) {
            float width;
            if (context is not null) {
                width = UiDraw.Measure(context, locale.NativeName, UiType.Small).X;
            } else {
                width = locale.NativeName.Length * 14f;
            }

            if (width > text) {
                text = width;
            }
        }

        return (int)MathF.Ceiling(PadX + UiLocaleFlag.Width + FlagTextGap + text + PadRight);
    }

    private static Rectangle RowBounds(Rectangle list, int index) {
        return new Rectangle(list.X, list.Y + index * RowHeight, list.Width, RowHeight);
    }

    private static int CurrentIndex() {
        var code = UiType.ActiveLocale;
        for (var i = 0; i < LocaleCatalog.All.Count; i++) {
            if (string.Equals(LocaleCatalog.All[i].Code, code, StringComparison.OrdinalIgnoreCase)) {
                return i;
            }
        }

        return 0;
    }

    private void Commit(int index) {
        if (index < 0 || index >= LocaleCatalog.All.Count) {
            return;
        }

        Selected?.Invoke(LocaleCatalog.All[index].Code);
        CloseOpen();
    }
}
