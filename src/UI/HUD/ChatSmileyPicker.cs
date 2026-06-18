using Microsoft.Xna.Framework;
using T1InvRec.Data.Chat;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;
using T1InvRec.UI.Widgets;

namespace T1InvRec.UI.HUD;

/// <summary>In-match smiley button + categorized popup above the composer.</summary>
public sealed class ChatSmileyPicker {
    public const int PanelRows = 3;
    public const int CellHeight = 54;
    public const int MinCell = 56;
    /// <summary>Picker hints sit under the icon; typeface will not go below 14px, so clip to the cell.</summary>
    public const float ShortcutScale = UiType.Caption * 0.55f;

    private readonly List<(ChatSmileyItem Item, Rectangle Bounds)> _cells = [];
    private readonly List<(string Category, Rectangle Bounds)> _tabs = [];
    private readonly UiScrollBar _bar = new() {
        Chrome = UiDraw.ScrollChrome.Code,
        ApplyWheel = false,
        WheelStep = 1
    };
    private int _scroll;
    private int _visibleRows = PanelRows;
    private int _totalRows;

    public bool Open { get; set; }

    public string Category { get; set; } = "faces";

    public Rectangle ButtonBounds { get; set; }

    public Rectangle PanelBounds { get; set; }

    public Rectangle ScrollTrack => _bar.Track;

    public bool Overflows => UiDraw.Overflows(_totalRows, _visibleRows);

    public bool Hovered { get; private set; }

    public bool Blocks(Point pointer) {
        return ButtonBounds.Contains(pointer) || (Open && PanelBounds.Contains(pointer));
    }

    public void Layout(Rectangle button, Rectangle panel) {
        ButtonBounds = button;
        PanelBounds = panel;
        _tabs.Clear();
        _cells.Clear();
        _totalRows = 0;
        _visibleRows = PanelRows;
        _bar.Track = Rectangle.Empty;
        var catalog = ChatSmileyCatalog.Current;
        if (catalog.Items.Count == 0 || panel.Width < 32) {
            return;
        }

        var categories = catalog.Categories;
        if (categories.Count == 0) {
            return;
        }

        if (!categories.Contains(Category, StringComparer.OrdinalIgnoreCase)) {
            Category = categories[0];
        }

        var pad = 6;
        var tabH = 22;
        var tabY = panel.Y + 4;
        var tabX = panel.X + pad;
        var tabGap = 4;
        var maxTab = Math.Max(48, (panel.Width - pad * 2 - tabGap * Math.Max(0, categories.Count - 1)) / Math.Max(1, categories.Count));
        foreach (var name in categories) {
            var w = Math.Min(90, maxTab);
            _tabs.Add((name, new Rectangle(tabX, tabY, w, tabH)));
            tabX += w + tabGap;
        }

        var items = catalog.InCategory(Category);
        var gridTop = tabY + tabH + 6;
        var innerH = Math.Max(1, panel.Bottom - pad - gridTop);
        var innerW = Math.Max(1, panel.Width - pad * 2);
        _visibleRows = Math.Max(1, innerH / CellHeight);
        var cols = Math.Max(3, innerW / MinCell);
        _totalRows = Math.Max(0, (int)MathF.Ceiling(items.Count / (float)cols));
        if (UiDraw.Overflows(_totalRows, _visibleRows)) {
            innerW = Math.Max(1, innerW - UiDraw.CodeScrollGutter(overflow: true));
            cols = Math.Max(3, innerW / MinCell);
            _totalRows = Math.Max(0, (int)MathF.Ceiling(items.Count / (float)cols));
            _bar.Track = new Rectangle(
                panel.Right - UiDraw.CodeScrollInset - UiDraw.ScrollWidth,
                gridTop,
                UiDraw.ScrollWidth,
                innerH);
        }

        var grid = new Rectangle(panel.X + pad, gridTop, innerW, innerH);
        var cellW = grid.Width / cols;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, _totalRows - _visibleRows));

        var visible = cols * _visibleRows;
        var start = _scroll * cols;
        var last = Math.Min(items.Count, start + visible);
        for (var i = start; i < last; i++) {
            var slot = i - start;
            var col = slot % cols;
            var row = slot / cols;
            _cells.Add((items[i], new Rectangle(grid.X + col * cellW, grid.Y + row * CellHeight, cellW, CellHeight)));
        }
    }

    public bool Update(UiInputSnapshot input, UiInputSnapshot previous, out ChatSmileyItem? pick) {
        pick = null;
        Hovered = Blocks(input.DesignPosition);
        if (Open && Overflows) {
            _scroll = _bar.Update(_scroll, _visibleRows, _totalRows, input, previous);
            if (_bar.Busy || (_bar.Track.Contains(input.DesignPosition) && (input.PrimaryDown || input.PrimaryPressed(previous)))) {
                return true;
            }
        }

        if (Open && PanelBounds.Contains(input.DesignPosition) && input.WheelDelta != 0) {
            _scroll = Math.Clamp(
                _scroll - Math.Sign(input.WheelDelta),
                0,
                Math.Max(0, _totalRows - _visibleRows));
            return true;
        }

        if (!input.PrimaryPressed(previous)) {
            return false;
        }

        if (ButtonBounds.Contains(input.DesignPosition)) {
            Open = !Open;
            return true;
        }

        if (!Open) {
            return false;
        }

        foreach (var (category, bounds) in _tabs) {
            if (!bounds.Contains(input.DesignPosition)) {
                continue;
            }

            Category = category;
            _scroll = 0;
            return true;
        }

        foreach (var (item, bounds) in _cells) {
            if (!bounds.Contains(input.DesignPosition)) {
                continue;
            }

            pick = item;
            return true;
        }

        if (!PanelBounds.Contains(input.DesignPosition)) {
            Open = false;
        }

        return PanelBounds.Contains(input.DesignPosition);
    }

    public void Draw(UiContext context, UiChatSmileys? smileys) {
        DrawButton(context, smileys);
        if (!Open || PanelBounds.Width <= 0) {
            return;
        }

        UiDraw.Fill(context, PanelBounds, UiTheme.PanelSolid);
        UiDraw.Border(context, PanelBounds, UiTheme.Orange);
        var tabScale = UiType.Caption * 0.85f;
        foreach (var (category, bounds) in _tabs) {
            var on = category.Equals(Category, StringComparison.OrdinalIgnoreCase);
            if (on) {
                UiDraw.Fill(context, bounds, UiTheme.FocusWash);
                UiDraw.Fill(context, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), UiTheme.Orange);
            }

            UiDraw.Text(
                context,
                CategoryLabel(category),
                new Vector2(bounds.X + 4, bounds.Y + 3),
                on ? UiTheme.TabOn : UiTheme.TextMuted,
                tabScale);
        }

        var icon = 26;
        foreach (var (item, bounds) in _cells) {
            var iconDest = new Rectangle(
                bounds.X + (bounds.Width - icon) / 2,
                bounds.Y + 2,
                icon,
                icon);
            if (smileys is null || !smileys.TryDrawId(context.SpriteBatch, item.Id, iconDest)) {
                UiDraw.Text(context, item.Glyph, new Vector2(iconDest.X, iconDest.Y), UiTheme.Text, UiType.Caption);
            }

            var labelBox = new Rectangle(
                bounds.X + 3,
                iconDest.Bottom + 1,
                Math.Max(1, bounds.Width - 6),
                Math.Max(1, bounds.Bottom - iconDest.Bottom - 3));
            var label = UiDraw.FitDots(context, item.PickerShortcut, labelBox.Width, ShortcutScale);
            if (string.IsNullOrEmpty(label)) {
                continue;
            }

            UiDraw.TextCentered(context, label, labelBox, UiTheme.TextMuted, ShortcutScale);
        }

        if (Overflows) {
            _bar.Draw(context, _scroll, _visibleRows, _totalRows);
        }
    }

    private void DrawButton(UiContext context, UiChatSmileys? smileys) {
        if (ButtonBounds.Width <= 0) {
            return;
        }

        UiDraw.Fill(context, ButtonBounds, UiTheme.BgRaised);
        UiDraw.FieldChrome(context, ButtonBounds, Open, Hovered && ButtonBounds.Contains(context.Pointer));
        var inner = Math.Max(12, ButtonBounds.Height - 10);
        var dest = new Rectangle(
            ButtonBounds.X + (ButtonBounds.Width - inner) / 2,
            ButtonBounds.Y + (ButtonBounds.Height - inner) / 2,
            inner,
            inner);
        if (smileys is null || !smileys.TryDrawId(context.SpriteBatch, "smile", dest)) {
            UiDraw.Text(context, ":)", new Vector2(ButtonBounds.X + 6, ButtonBounds.Y + 6), UiTheme.Orange, UiType.Caption);
        }
    }

    public static string CategoryLabel(string category) {
        var key = "ui.chat.smileys." + category;
        var label = UiLocalizationBridge.Get(key);
        return label == key ? category : label;
    }

    public static int PanelHeight(float uiScale) {
        return ChatHudPlace.Px(22 + 6 + PanelRows * CellHeight + 12, uiScale);
    }
}
