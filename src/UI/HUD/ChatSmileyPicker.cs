using Microsoft.Xna.Framework;
using T1InvRec.Data.Chat;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.HUD;

/// <summary>In-match smiley button + categorized popup above the composer.</summary>
public sealed class ChatSmileyPicker {
    public const int PanelRows = 3;

    private readonly List<(ChatSmileyItem Item, Rectangle Bounds)> _cells = [];
    private readonly List<(string Category, Rectangle Bounds)> _tabs = [];
    private int _scroll;

    public bool Open { get; set; }

    public string Category { get; set; } = "faces";

    public Rectangle ButtonBounds { get; set; }

    public Rectangle PanelBounds { get; set; }

    public bool Hovered { get; private set; }

    public bool Blocks(Point pointer) {
        return ButtonBounds.Contains(pointer) || (Open && PanelBounds.Contains(pointer));
    }

    public void Layout(Rectangle button, Rectangle panel) {
        ButtonBounds = button;
        PanelBounds = panel;
        _tabs.Clear();
        _cells.Clear();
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
        var grid = new Rectangle(panel.X + pad, gridTop, panel.Width - pad * 2, Math.Max(1, panel.Bottom - pad - gridTop));
        const int minCell = 56;
        var cols = Math.Max(3, grid.Width / minCell);
        var cellW = grid.Width / cols;
        var cellH = 54;
        var rows = Math.Max(1, grid.Height / cellH);
        var visible = cols * rows;
        var maxScroll = Math.Max(0, (int)MathF.Ceiling(items.Count / (float)cols) - rows);
        _scroll = Math.Clamp(_scroll, 0, maxScroll);
        var start = _scroll * cols;
        var last = Math.Min(items.Count, start + visible);
        for (var i = start; i < last; i++) {
            var slot = i - start;
            var col = slot % cols;
            var row = slot / cols;
            _cells.Add((items[i], new Rectangle(grid.X + col * cellW, grid.Y + row * cellH, cellW, cellH)));
        }
    }

    public bool Update(UiInputSnapshot input, UiInputSnapshot previous, out ChatSmileyItem? pick) {
        pick = null;
        Hovered = Blocks(input.DesignPosition);
        if (Open && PanelBounds.Contains(input.DesignPosition) && input.WheelDelta != 0) {
            _scroll -= Math.Sign(input.WheelDelta);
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

        var icon = 28;
        var labelScale = UiType.Caption * 0.72f;
        foreach (var (item, bounds) in _cells) {
            var iconDest = new Rectangle(
                bounds.X + (bounds.Width - icon) / 2,
                bounds.Y + 2,
                icon,
                icon);
            if (smileys is null || !smileys.TryDrawId(context.SpriteBatch, item.Id, iconDest)) {
                UiDraw.Text(context, item.Glyph, new Vector2(iconDest.X, iconDest.Y), UiTheme.Text, UiType.Caption);
            }

            var label = item.Shortcut;
            var width = UiDraw.Measure(context, label, labelScale).X;
            var lx = bounds.X + (bounds.Width - width) * 0.5f;
            UiDraw.Text(
                context,
                label,
                new Vector2(MathF.Round(lx), iconDest.Bottom + 1),
                UiTheme.TextMuted,
                labelScale);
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
        return ChatHudPlace.Px(22 + 6 + PanelRows * 54 + 12, uiScale);
    }
}
