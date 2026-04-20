using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.UI.Core;
using T1InvRec.UI.Localization;

namespace T1InvRec.UI.HUD;

/*
 * File: src/UI/HUD/HudOverlay.cs
 *
 * RA2 / Yuri's Revenge Allied sidebar: credits, radar, repair/sell, tabs, 2-column build grid.
 */

public enum Ra2Tab {
    Buildings,
    Defense,
    Infantry,
    Vehicles
}

public sealed class HudSlot {
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string IconKey { get; init; }
    public int Cost { get; init; }
    public bool InProgress { get; init; }
    public float Progress { get; init; }
    public bool Ready { get; init; }
}

/// <summary>In-match RA2-style right sidebar.</summary>
public sealed class HudOverlay {
    private static readonly Color AlliedBlue = new(48, 80, 140);
    private static readonly Color Silver = new(180, 188, 196);

    public int Credits { get; set; }
    public int Winner { get; set; } = -1;
    public int LocalPlayer { get; set; }
    public Ra2Tab Tab { get; set; }
    public bool RepairMode { get; set; }
    public bool SellMode { get; set; }
    public bool BuildingsUnlocked { get; set; } = true;
    public bool DefenseUnlocked { get; set; }
    public bool InfantryUnlocked { get; set; }
    public bool VehiclesUnlocked { get; set; }
    public IReadOnlyList<HudSlot> Slots { get; set; } = [];
    public Rectangle Sidebar { get; private set; }
    public Rectangle MinimapBounds { get; private set; }
    public int SidebarWidth { get; private set; }
    public float Time { get; set; }

    public event Action<string>? ActionPicked;
    public event Action? ReturnToMenu;
    public event Action<Ra2Tab>? TabPicked;
    public event Action? RepairToggled;
    public event Action? SellToggled;
    public event Action<float, float>? MinimapClicked;

    private Rectangle _repairRect;
    private Rectangle _sellRect;
    private Rectangle[] _tabRects = new Rectangle[4];
    private readonly List<Rectangle> _slotRects = [];
    private Rectangle _returnRect;
    private bool _prevDown;
    private int _hoverSlot = -1;
    private int _hoverTab = -1;
    private bool _hoverRepair;
    private bool _hoverSell;

    public void Layout(int vw, int vh) {
        SidebarWidth = Math.Max(220, vh * 168 / 480);
        Sidebar = new Rectangle(vw - SidebarWidth, 0, SidebarWidth, vh);
        var pad = Math.Max(8, SidebarWidth / 18);
        var inner = SidebarWidth - pad * 2;
        var y = pad;
        y += (int)(vh * 0.04f) + pad;
        MinimapBounds = new Rectangle(Sidebar.X + pad, y, inner, inner);
        y = MinimapBounds.Bottom + pad;
        var btnW = (inner - pad) / 2;
        var btnH = Math.Max(28, vh / 28);
        _repairRect = new Rectangle(Sidebar.X + pad, y, btnW, btnH);
        _sellRect = new Rectangle(_repairRect.Right + pad, y, btnW, btnH);
        y = _repairRect.Bottom + pad;
        var tabW = inner / 4;
        for (var i = 0; i < 4; i++) {
            _tabRects[i] = new Rectangle(Sidebar.X + pad + i * tabW, y, tabW - 2, btnH);
        }

        y = _tabRects[0].Bottom + pad;
        _slotRects.Clear();
        var slotW = (inner - pad) / 2;
        var slotH = Math.Max(44, vh / 16);
        for (var row = 0; row < 6; row++) {
            for (var col = 0; col < 2; col++) {
                _slotRects.Add(new Rectangle(Sidebar.X + pad + col * (slotW + pad), y + row * (slotH + 4), slotW, slotH));
            }
        }

        _returnRect = new Rectangle(vw / 2 - 200, vh / 2 + 40, 400, 64);
    }

    public bool Contains(Point screen) => Sidebar.Contains(screen);

    public void Update(Point pos, bool primaryDown) {
        _hoverRepair = _repairRect.Contains(pos);
        _hoverSell = _sellRect.Contains(pos);
        _hoverTab = -1;
        for (var i = 0; i < 4; i++) {
            if (_tabRects[i].Contains(pos)) {
                _hoverTab = i;
            }
        }

        _hoverSlot = -1;
        for (var i = 0; i < Math.Min(Slots.Count, _slotRects.Count); i++) {
            if (_slotRects[i].Contains(pos)) {
                _hoverSlot = i;
            }
        }

        var released = _prevDown && !primaryDown;
        _prevDown = primaryDown;
        if (!released) {
            return;
        }

        if (Winner >= 0 && _returnRect.Contains(pos)) {
            ReturnToMenu?.Invoke();
            return;
        }

        if (_repairRect.Contains(pos)) {
            RepairToggled?.Invoke();
            return;
        }

        if (_sellRect.Contains(pos)) {
            SellToggled?.Invoke();
            return;
        }

        for (var i = 0; i < 4; i++) {
            if (_tabRects[i].Contains(pos) && TabUnlocked((Ra2Tab)i)) {
                TabPicked?.Invoke((Ra2Tab)i);
                return;
            }
        }

        if (MinimapBounds.Contains(pos)) {
            var u = (pos.X - MinimapBounds.X) / (float)MinimapBounds.Width;
            var v = (pos.Y - MinimapBounds.Y) / (float)MinimapBounds.Height;
            MinimapClicked?.Invoke(u, v);
            return;
        }

        for (var i = 0; i < Math.Min(Slots.Count, _slotRects.Count); i++) {
            if (_slotRects[i].Contains(pos)) {
                ActionPicked?.Invoke(Slots[i].Id);
                return;
            }
        }
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, SpriteFont font, IReadOnlyDictionary<string, Texture2D> textures) {
        Fill(batch, pixel, Sidebar, new Color(118, 124, 132));
        Fill(batch, pixel, new Rectangle(Sidebar.X, 0, 4, Sidebar.Height), new Color(210, 214, 220));
        Fill(batch, pixel, new Rectangle(Sidebar.Right - 4, 0, 4, Sidebar.Height), new Color(48, 52, 58));
        UiPixel.Border(batch, pixel, Sidebar, new Color(32, 36, 42), 2);
        var creditBar = new Rectangle(Sidebar.X + 10, 8, Sidebar.Width - 20, 28);
        Fill(batch, pixel, creditBar, Color.Black);
        UiPixel.Border(batch, pixel, creditBar, new Color(80, 84, 90), 1);
        var creditText = Credits.ToString();
        var creditSize = SpriteFontText.Measure(font, creditText, 0.85f);
        SpriteFontText.Draw(batch, font, creditText, new Vector2(creditBar.Right - creditSize.X - 8, 10), Color.White, 0.85f);

        Fill(batch, pixel, new Rectangle(MinimapBounds.X - 4, MinimapBounds.Y - 4, MinimapBounds.Width + 8, MinimapBounds.Height + 8), new Color(160, 166, 176));
        UiPixel.Border(batch, pixel, new Rectangle(MinimapBounds.X - 4, MinimapBounds.Y - 4, MinimapBounds.Width + 8, MinimapBounds.Height + 8), new Color(230, 232, 236), 2);
        UiPixel.Border(batch, pixel, MinimapBounds, Color.Black, 2);

        DrawChromeButton(batch, pixel, font, textures, _repairRect, "REPAIR", "btn_repair", RepairMode, _hoverRepair);
        DrawChromeButton(batch, pixel, font, textures, _sellRect, "SELL", "btn_sell", SellMode, _hoverSell);

        DrawTab(batch, pixel, textures, _tabRects[0], "tab_buildings", Tab == Ra2Tab.Buildings, BuildingsUnlocked, _hoverTab == 0);
        DrawTab(batch, pixel, textures, _tabRects[1], "tab_defense", Tab == Ra2Tab.Defense, DefenseUnlocked, _hoverTab == 1);
        DrawTab(batch, pixel, textures, _tabRects[2], "tab_infantry", Tab == Ra2Tab.Infantry, InfantryUnlocked, _hoverTab == 2);
        DrawTab(batch, pixel, textures, _tabRects[3], "tab_vehicles", Tab == Ra2Tab.Vehicles, VehiclesUnlocked, _hoverTab == 3);

        for (var i = 0; i < _slotRects.Count; i++) {
            var rect = _slotRects[i];
            var hover = i == _hoverSlot;
            Panel(batch, pixel, rect, new Color(8, 10, 14), hover ? UiTheme.Orange : new Color(70, 78, 88), hover ? 2 : 1);
            if (i >= Slots.Count) {
                continue;
            }

            var slot = Slots[i];
            if (textures.TryGetValue(slot.IconKey, out var icon)) {
                batch.Draw(icon, new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 20), Color.White);
            }

            if (slot.InProgress) {
                var h = (int)(rect.Height * (1f - slot.Progress));
                Fill(batch, pixel, new Rectangle(rect.X, rect.Y, rect.Width, h), new Color(0, 0, 0, 160));
            }

            if (slot.Ready && (int)(Time * 4) % 2 == 0) {
                UiPixel.Border(batch, pixel, rect, Color.Lime, 2);
            }

            SpriteFontText.Draw(batch, font, slot.Label, new Vector2(rect.X + 4, rect.Bottom - 16), hover ? UiTheme.Orange : Color.White, 0.42f);
        }

        if (Winner < 0) {
            return;
        }

        var vw = batch.GraphicsDevice.Viewport.Width;
        var vh = batch.GraphicsDevice.Viewport.Height;
        Fill(batch, pixel, new Rectangle(0, 0, vw, vh), new Color(0, 0, 0, 120));
        var text = Winner == LocalPlayer ? UiLocalizationBridge.Get("ui.hud.victory") : UiLocalizationBridge.Get("ui.hud.defeat");
        var size = SpriteFontText.Measure(font, text, 1.4f);
        SpriteFontText.Draw(batch, font, text, new Vector2((vw - size.X) / 2f, vh / 2f - 40), Color.White, 1.4f);
        DrawChromeButton(batch, pixel, font, textures, _returnRect, UiLocalizationBridge.Get("ui.hud.return_menu"), "", false, false);
    }

    private bool TabUnlocked(Ra2Tab tab) => tab switch {
        Ra2Tab.Buildings => BuildingsUnlocked,
        Ra2Tab.Defense => DefenseUnlocked,
        Ra2Tab.Infantry => InfantryUnlocked,
        Ra2Tab.Vehicles => VehiclesUnlocked,
        _ => false
    };

    private static void DrawChromeButton(
        SpriteBatch batch,
        Texture2D pixel,
        SpriteFont font,
        IReadOnlyDictionary<string, Texture2D> textures,
        Rectangle rect,
        string label,
        string iconKey,
        bool on,
        bool hover) {
        var fill = on ? new Color(80, 140, 40) : hover ? new Color(48, 96, 176) : AlliedBlue;
        Panel(batch, pixel, rect, fill, hover || on ? UiTheme.Orange : Silver, hover ? 2 : 1);
        if (iconKey.Length > 0 && textures.TryGetValue(iconKey, out var icon)) {
            batch.Draw(icon, new Rectangle(rect.X + 4, rect.Y + 4, 22, rect.Height - 8), Color.White);
        }

        var size = SpriteFontText.Measure(font, label, 0.48f);
        SpriteFontText.Draw(batch, font, label, new Vector2(rect.X + (rect.Width - size.X) / 2f, rect.Y + 6), Color.White, 0.48f);
    }

    private static void DrawTab(
        SpriteBatch batch,
        Texture2D pixel,
        IReadOnlyDictionary<string, Texture2D> textures,
        Rectangle rect,
        string iconKey,
        bool on,
        bool unlocked,
        bool hover) {
        var fill = !unlocked ? new Color(28, 32, 36) : on ? new Color(60, 120, 200) : hover ? new Color(48, 96, 176) : AlliedBlue;
        Panel(batch, pixel, rect, fill, unlocked && (hover || on) ? UiTheme.Orange : Silver, 1);
        if (textures.TryGetValue(iconKey, out var icon)) {
            batch.Draw(icon, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4), unlocked ? Color.White : new Color(80, 80, 80));
        }
    }

    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color color) {
        UiPixel.Fill(batch, pixel, bounds, color);
    }

    private static void Panel(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color fill, Color border, int thickness) {
        Fill(batch, pixel, bounds, fill);
        UiPixel.Border(batch, pixel, bounds, border, thickness);
    }
}
