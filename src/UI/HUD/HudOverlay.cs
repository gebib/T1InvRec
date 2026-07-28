using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Input;
using T1InvRec.Data.Text;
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
    Vehicles,
    Superweapons
}

public sealed class HudSlot {
    public required string Id { get; init; }
    public required string Label { get; init; }
    public required string IconKey { get; init; }
    public int Cost { get; init; }
    public bool Locked { get; init; }
    public bool InProgress { get; init; }
    public float Progress { get; init; }
    public bool Ready { get; init; }
    public bool Standby { get; init; }
    public HudPauseKind Pause { get; init; }
    public bool Dimmed { get; init; }
    public int QueueCount { get; init; }
    public int OwnedCount { get; init; }
    public bool CameoClock { get; init; }
    public bool ReadyDot { get; init; }
}

/// <summary>In-match RA2-style right sidebar.</summary>
public sealed class HudOverlay {
    public int Credits { get; set; }
    public int Ore { get; set; }
    public int Oil { get; set; }
    public int Water { get; set; }
    public int Geo { get; set; }
    public int Specimens { get; set; }
    public int PowerProvided { get; set; }
    public int PowerRequired { get; set; }
    public bool LowPower { get; set; }
    public FactionId Faction { get; set; }
    public int Winner { get; set; } = -1;
    public int LocalPlayer { get; set; }
    public Ra2Tab Tab { get; set; }
    public bool RepairMode { get; set; }
    public bool SellMode { get; set; }
    public bool BuildingsUnlocked { get; set; } = true;
    public bool DefenseUnlocked { get; set; }
    public bool InfantryUnlocked { get; set; }
    public bool VehiclesUnlocked { get; set; }
    public bool SuperweaponsUnlocked { get; set; }
    public bool SuperweaponReady { get; set; }
    /// <summary>Per-tab ready pulse (buildings / defense / infantry / vehicles / superweapons).</summary>
    public bool[] TabReady { get; } = new bool[5];
    public bool HasRadar { get; set; }
    public IReadOnlyList<SwClockRow> SuperweaponClocks { get; set; } = [];
    public IReadOnlyList<HudSlot> Slots { get; set; } = [];
    public int SlotCapacity { get; set; }
    public UiTypeface? Typeface { get; set; }
    /// <summary>Local slot color. Cameo magenta patches remap through <see cref="RecolorCameo"/>.</summary>
    public Color CameoTeam { get; set; } = Color.White;
    public Func<Texture2D, Color, Texture2D>? RecolorCameo { get; set; }
    public Rectangle Sidebar { get; private set; }
    public Rectangle MinimapBounds { get; private set; }
    public IReadOnlyList<Rectangle> TabRects => _tabRects;
    public int SidebarWidth { get; private set; }
    public float Time { get; set; }
    public string ClockText { get; set; } = "00:00";

    public bool DiplomacyOpen { get; set; }
    public IReadOnlyList<DiplomacyRow> DiplomacyRows { get; set; } = [];

    public event Action<string>? ActionPicked;
    public event Action<string>? HoldCancelPicked;
    public event Action? ReturnToMenu;
    public event Action<Ra2Tab>? TabPicked;
    public event Action? RepairToggled;
    public event Action? SellToggled;
    public event Action<float, float>? MinimapClicked;
    public event Action<int>? DiplomacyAllyToggled;

    private Rectangle _repairRect;
    private Rectangle _sellRect;
    private Rectangle[] _tabRects = new Rectangle[5];
    private readonly List<Rectangle> _slotRects = [];
    private Rectangle _returnRect;
    private bool _prevDown;
    private bool _prevSecondary;
    private int _hoverSlot = -1;
    private int _hoverTab = -1;
    private bool _hoverRepair;
    private bool _hoverSell;
    private readonly List<Rectangle> _diplomacyRects = [];
    private Rectangle _diplomacyPanel;
    private float _uiScale = 1f;
    private int _pad;
    private int _creditsH;
    private int _scrollY;
    private int _maxScroll;
    private int _rowStride;
    private int _scrollGrabY;
    private bool _scrollDragging;
    private Ra2Tab _scrollTab;
    private Rectangle _slotViewport;
    private Rectangle _scrollTrack;

    public bool ShowsScroll => _maxScroll > 0;

    public bool WantsWheel(Point pos) {
        return _slotViewport.Height > 0 && (_slotViewport.Contains(pos) || _scrollTrack.Contains(pos));
    }

    public void ScrollBy(int wheelDelta) {
        if (_maxScroll <= 0 || wheelDelta == 0) {
            return;
        }

        var step = Math.Max(1, _rowStride);
        _scrollY = Math.Clamp(_scrollY - Math.Sign(wheelDelta) * step, 0, _maxScroll);
    }

    public void Layout(int vw, int vh) {
        Layout(vw, vh, _uiScale <= 0f ? 1f : _uiScale);
    }

    public void Layout(int vw, int vh, float uiScale) {
        _uiScale = Math.Max(0.5f, uiScale);
        if (_scrollTab != Tab) {
            _scrollY = 0;
            _scrollTab = Tab;
        }

        int Px(int design) => Math.Max(1, (int)MathF.Round(design * _uiScale));
        _pad = Px(10);
        _creditsH = Px(78);
        var btnH = Px(34);
        var tabH = Px(56);
        var slotH = Px(92);
        var gap = Px(4);
        var scrollW = Px(8);
        SidebarWidth = Px(336);
        var x = Math.Max(0, vw - SidebarWidth);
        var inner = Math.Max(32, SidebarWidth - _pad * 2);
        var y = _pad + _creditsH + _pad;
        MinimapBounds = new Rectangle(x + _pad, y, inner, inner);
        y = MinimapBounds.Bottom + _pad;
        var btnW = (inner - _pad) / 2;
        _repairRect = new Rectangle(x + _pad, y, btnW, btnH);
        _sellRect = new Rectangle(_repairRect.Right + _pad, y, btnW, btnH);
        y = _repairRect.Bottom + _pad;
        const int tabCount = 5;
        var tabW = inner / tabCount;
        for (var i = 0; i < _tabRects.Length; i++) {
            _tabRects[i] = i < tabCount
                ? new Rectangle(x + _pad + i * tabW, y, tabW - 2, tabH)
                : Rectangle.Empty;
        }

        y = _tabRects[0].Bottom + _pad;
        _rowStride = slotH + gap;
        var cells = Math.Max(Slots.Count, Math.Max(0, SlotCapacity));
        if ((cells & 1) == 1) {
            cells++;
        }

        var rows = cells / 2;
        var contentH = rows <= 0 ? 0 : rows * _rowStride - gap;
        var currentRows = (Slots.Count + 1) / 2;
        var currentH = currentRows <= 0 ? 0 : currentRows * _rowStride - gap;
        var maxGridH = Math.Max(0, vh - y - _pad);
        var viewH = Math.Min(contentH, maxGridH);
        _maxScroll = Math.Max(0, currentH - viewH);
        _scrollY = Math.Clamp(_scrollY, 0, _maxScroll);
        var showScroll = _maxScroll > 0;
        var slotInner = showScroll ? Math.Max(32, inner - scrollW - _pad / 2) : inner;
        var slotW = Math.Max(24, (slotInner - _pad) / 2);
        var rowsFit = viewH <= 0 || _rowStride <= 0
            ? 0
            : Math.Max(0, (viewH + gap + _rowStride - 1) / _rowStride);
        var drawCells = Math.Max(Slots.Count, rowsFit * 2);
        _slotRects.Clear();
        for (var i = 0; i < drawCells; i++) {
            var row = i / 2;
            var col = i % 2;
            _slotRects.Add(new Rectangle(
                x + _pad + col * (slotW + _pad),
                y + row * _rowStride - _scrollY,
                slotW,
                slotH));
        }

        _slotViewport = new Rectangle(x + _pad, y, inner, viewH);
        _scrollTrack = showScroll
            ? new Rectangle(x + SidebarWidth - _pad - scrollW, y, scrollW, Math.Max(1, viewH))
            : Rectangle.Empty;
        var sidebarH = Math.Min(vh, y + viewH + _pad);
        Sidebar = new Rectangle(x, 0, SidebarWidth, Math.Max(y, sidebarH));
        _returnRect = new Rectangle(vw / 2 - 200, vh / 2 + 40, 400, 64);
    }

    public bool Contains(Point screen) => Sidebar.Contains(screen);

    public void ResetPointer() {
        _prevDown = false;
        _prevSecondary = false;
        _scrollDragging = false;
        _hoverSlot = -1;
        _hoverTab = -1;
        _hoverRepair = false;
        _hoverSell = false;
    }

    public void Update(Point pos, bool primaryDown, bool secondaryDown = false) {
        if (!InputListen.WindowActive) {
            ResetPointer();
            return;
        }
        _hoverRepair = _repairRect.Contains(pos);
        _hoverSell = _sellRect.Contains(pos);
        _hoverTab = -1;
        for (var i = 0; i < _tabRects.Length; i++) {
            if (_tabRects[i].Width > 0 && _tabRects[i].Contains(pos)) {
                _hoverTab = i;
            }
        }

        _hoverSlot = -1;
        if (_slotViewport.Contains(pos)) {
            for (var i = 0; i < Math.Min(Slots.Count, _slotRects.Count); i++) {
                if (VisibleSlot(_slotRects[i]).Contains(pos)) {
                    _hoverSlot = i;
                }
            }
        }

        var pressed = primaryDown && !_prevDown;
        var wasDragging = _scrollDragging;
        if (_maxScroll > 0) {
            _scrollY = UiDraw.ScrollByPointer(
                _scrollTrack,
                _scrollY,
                _slotViewport.Height,
                _slotViewport.Height + _maxScroll,
                pos,
                true,
                primaryDown,
                pressed,
                ref _scrollDragging,
                ref _scrollGrabY);
        } else {
            _scrollDragging = false;
        }

        var released = _prevDown && !primaryDown;
        var consumeRelease = wasDragging || _scrollDragging || _scrollTrack.Contains(pos);
        var secondaryReleased = _prevSecondary && !secondaryDown;
        _prevDown = primaryDown;
        _prevSecondary = secondaryDown;
        if (secondaryReleased && !consumeRelease) {
            for (var i = 0; i < Math.Min(Slots.Count, _slotRects.Count); i++) {
                if (VisibleSlot(_slotRects[i]).Contains(pos)) {
                    HoldCancelPicked?.Invoke(Slots[i].Id);
                    return;
                }
            }
        }

        if (!released || consumeRelease) {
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

        for (var i = 0; i < _tabRects.Length; i++) {
            if (_tabRects[i].Width > 0 && _tabRects[i].Contains(pos) && TabUnlocked((Ra2Tab)i)) {
                TabPicked?.Invoke((Ra2Tab)i);
                return;
            }
        }

        if (DiplomacyOpen) {
            for (var i = 0; i < Math.Min(DiplomacyRows.Count, _diplomacyRects.Count); i++) {
                if (_diplomacyRects[i].Contains(pos)) {
                    DiplomacyAllyToggled?.Invoke(DiplomacyRows[i].PlayerId);
                    return;
                }
            }
        }

        if (MinimapBounds.Contains(pos) && HasRadar && !LowPower) {
            var u = (pos.X - MinimapBounds.X) / (float)MinimapBounds.Width;
            var v = (pos.Y - MinimapBounds.Y) / (float)MinimapBounds.Height;
            MinimapClicked?.Invoke(u, v);
            return;
        }

        for (var i = 0; i < Math.Min(Slots.Count, _slotRects.Count); i++) {
            if (VisibleSlot(_slotRects[i]).Contains(pos) && !Slots[i].Locked && !Slots[i].Dimmed) {
                ActionPicked?.Invoke(Slots[i].Id);
                return;
            }
        }
    }

    public void Draw(SpriteBatch batch, Texture2D pixel, SpriteFont font, IReadOnlyDictionary<string, Texture2D> textures) {
        DrawClock(batch, pixel, font);
        DrawDiplomacy(batch, pixel, font);
        textures.TryGetValue("hud_metal", out var metal);
        FillMetal(batch, pixel, metal, Sidebar, new Color(36, 42, 50));
        Bevel(batch, pixel, Sidebar, raised: true);
        Fill(batch, pixel, new Rectangle(Sidebar.X, 0, 3, Sidebar.Height), UiTheme.Cyan);
        var bar = new Rectangle(Sidebar.X + _pad, _pad, Sidebar.Width - _pad * 2, _creditsH);
        RecessedWell(batch, pixel, bar);
        string line1;
        string line2;
        if (Faction == FactionId.UFO_Kethrani) {
            line1 = $"ORE {Ore}   WATER {Water}   GEO {Geo}";
            line2 = LowPower
                ? $"SPEC {Specimens}   POWER {PowerProvided}/{PowerRequired}  LOW"
                : $"SPEC {Specimens}   POWER {PowerProvided}/{PowerRequired}";
        } else {
            line1 = $"$ {Credits}   ORE {Ore}   OIL {Oil}";
            line2 = LowPower
                ? $"POWER {PowerProvided}/{PowerRequired}  LOW"
                : $"POWER {PowerProvided}/{PowerRequired}";
        }

        DrawText(batch, font, line1, new Vector2(bar.X + 8, bar.Y + 6), new Color(232, 196, 110), Type(UiType.Small));
        DrawText(batch, font, line2, new Vector2(bar.X + 8, bar.Y + 6 + UiTypeface.LineBox(Type(UiType.Small), line1)), LowPower ? new Color(255, 72, 48) : PowerColor(), Type(UiType.Small));
        DrawPowerBar(batch, pixel, bar);

        var radar = new Rectangle(MinimapBounds.X - 5, MinimapBounds.Y - 5, MinimapBounds.Width + 10, MinimapBounds.Height + 10);
        Fill(batch, pixel, radar, new Color(52, 58, 66));
        Bevel(batch, pixel, radar, raised: true);
        UiPixel.Border(batch, pixel, MinimapBounds, Color.Black, 2);
        DrawMinimapPlaceholder(batch, pixel, font, textures);

        DrawChromeButton(batch, pixel, font, textures, _repairRect, "REPAIR", "btn_repair", RepairMode, _hoverRepair);
        DrawChromeButton(batch, pixel, font, textures, _sellRect, "SELL", "btn_sell", SellMode, _hoverSell);

        var tabStrip = Rectangle.Union(_tabRects[0], _tabRects[4]);
        tabStrip.Inflate(2, 2);
        Fill(batch, pixel, tabStrip, new Color(58, 64, 72));
        Bevel(batch, pixel, tabStrip, raised: true);
        DrawTab(batch, pixel, textures, _tabRects[0], "tab_buildings", Tab == Ra2Tab.Buildings, BuildingsUnlocked, _hoverTab == 0, TabReady[0], Time);
        DrawTab(batch, pixel, textures, _tabRects[1], "tab_defense", Tab == Ra2Tab.Defense, DefenseUnlocked, _hoverTab == 1, TabReady[1], Time);
        DrawTab(batch, pixel, textures, _tabRects[2], "tab_infantry", Tab == Ra2Tab.Infantry, InfantryUnlocked, _hoverTab == 2, TabReady[2], Time);
        DrawTab(batch, pixel, textures, _tabRects[3], "tab_vehicles", Tab == Ra2Tab.Vehicles, VehiclesUnlocked, _hoverTab == 3, TabReady[3], Time);
        DrawTab(batch, pixel, textures, _tabRects[4], "tab_superweapons", Tab == Ra2Tab.Superweapons, SuperweaponsUnlocked, _hoverTab == 4, TabReady[4] || SuperweaponReady, Time);

        for (var i = 0; i < _slotRects.Count; i++) {
            var rect = VisibleSlot(_slotRects[i]);
            if (rect.Width <= 0 || rect.Height <= 0) {
                continue;
            }

            var hover = i == _hoverSlot;
            RecessedWell(batch, pixel, rect);
            if (hover) {
                UiPixel.Border(batch, pixel, rect, UiTheme.Cyan, 2);
            }
            if (i >= Slots.Count) {
                continue;
            }

            var slot = Slots[i];
            var iconTint = slot.Locked || slot.Dimmed ? new Color(70, 74, 80) : Color.White;
            if (textures.TryGetValue(slot.IconKey, out var icon)) {
                var painted = RecolorCameo?.Invoke(icon, CameoTeam) ?? icon;
                var box = SquareInside(new Rectangle(rect.X + 6, rect.Y + 4, rect.Width - 12, Math.Max(24, rect.Height - 24)));
                var dest = Contain(painted.Width, painted.Height, box);
                batch.Draw(painted, dest, iconTint);
                if (slot.CameoClock && slot.Progress < 0.999f) {
                    DrawCameoClock(batch, pixel, dest, slot.Progress);
                }
            }

            if (slot.InProgress && !slot.CameoClock) {
                var h = (int)(rect.Height * (1f - slot.Progress));
                Fill(batch, pixel, new Rectangle(rect.X, rect.Y, rect.Width, h), new Color(0, 0, 0, 160));
            }

            if (slot.Dimmed && !slot.Ready) {
                Fill(batch, pixel, rect, new Color(0, 0, 0, 140));
            }

            if (slot.Pause != HudPauseKind.None) {
                Fill(batch, pixel, rect, new Color(8, 12, 18, 150));
                DrawPauseBanner(batch, font, rect, slot.Pause);
            }

            if (slot.ReadyDot && slot.Ready) {
                var flash = (int)(Time * 6) % 2 == 0;
                var dot = new Rectangle(rect.Right - 16, rect.Bottom - 16, 10, 10);
                Fill(batch, pixel, dot, flash ? new Color(255, 32, 24) : new Color(120, 16, 12));
                UiPixel.Border(batch, pixel, dot, new Color(40, 0, 0), 1);
            }

            if (slot.Ready && !slot.ReadyDot && (int)(Time * 4) % 2 == 0) {
                UiPixel.Border(batch, pixel, rect, Color.Lime, 2);
            }

            if (slot.Locked) {
                Fill(batch, pixel, rect, new Color(0, 0, 0, 120));
            }

            DrawCountBadge(batch, pixel, font, new Rectangle(rect.Right - 22, rect.Y + 3, 19, 16), slot.QueueCount, new Color(232, 168, 48), new Color(36, 22, 8));
            DrawCountBadge(batch, pixel, font, new Rectangle(rect.X + 3, rect.Bottom - 36, 19, 16), slot.OwnedCount, new Color(72, 210, 196), new Color(6, 24, 28));

            var label = FitLabel(font, slot.Label, rect.Width - 8, Type(UiType.Caption));
            var labelColor = slot.Locked || slot.Dimmed ? UiTheme.TextMuted : hover ? UiTheme.Orange : Color.White;
            var labelH = Measure(font, label, Type(UiType.Caption)).Y;
            if (rect.Height > labelH + 4 && slot.Pause == HudPauseKind.None) {
                DrawText(batch, font, label, new Vector2(rect.X + 4, rect.Bottom - labelH - 3), labelColor, Type(UiType.Caption));
            }
        }

        DrawScroll(batch, pixel);

        if (Winner < 0) {
            return;
        }

        var vw = batch.GraphicsDevice.Viewport.Width;
        var vh = batch.GraphicsDevice.Viewport.Height;
        Fill(batch, pixel, new Rectangle(0, 0, vw, vh), new Color(0, 0, 0, 120));
        var text = Winner == LocalPlayer ? UiLocalizationBridge.Get("ui.hud.victory") : UiLocalizationBridge.Get("ui.hud.defeat");
        var size = Measure(font, text, Type(UiType.Display));
        DrawText(batch, font, text, new Vector2((vw - size.X) / 2f, vh / 2f - 40), Color.White, Type(UiType.Display));
        DrawChromeButton(batch, pixel, font, textures, _returnRect, UiLocalizationBridge.Get("ui.hud.return_menu"), "", false, false);
    }

    private void DrawDiplomacy(SpriteBatch batch, Texture2D pixel, SpriteFont font) {
        if (!DiplomacyOpen) {
            _diplomacyPanel = Rectangle.Empty;
            _diplomacyRects.Clear();
            return;
        }

        var w = 280;
        var rowH = 36;
        var h = 48 + DiplomacyRows.Count * rowH;
        _diplomacyPanel = new Rectangle(Sidebar.X - w - 12, 80, w, Math.Max(80, h));
        Fill(batch, pixel, _diplomacyPanel, new Color(8, 14, 20, 230));
        UiPixel.Border(batch, pixel, _diplomacyPanel, UiTheme.Cyan, 1);
        DrawText(batch, font, "DIPLOMACY", new Vector2(_diplomacyPanel.X + 12, _diplomacyPanel.Y + 10), new Color(232, 210, 140), Type(UiType.Small));
        _diplomacyRects.Clear();
        for (var i = 0; i < DiplomacyRows.Count; i++) {
            var row = DiplomacyRows[i];
            var rect = new Rectangle(_diplomacyPanel.X + 10, _diplomacyPanel.Y + 40 + i * rowH, _diplomacyPanel.Width - 20, rowH - 4);
            _diplomacyRects.Add(rect);
            Fill(batch, pixel, rect, new Color(16, 24, 32, 220));
            Fill(batch, pixel, new Rectangle(rect.X + 6, rect.Y + 10, 14, 14), row.Color);
            var stance = row.Allied ? "ALLY" : "WAR";
            DrawText(batch, font, row.Name, new Vector2(rect.X + 28, rect.Y + 8), Color.White, Type(UiType.Caption));
            var stanceSize = Measure(font, stance, Type(UiType.Caption));
            DrawText(batch, font, stance, new Vector2(rect.Right - stanceSize.X - 8, rect.Y + 8), row.Allied ? new Color(80, 220, 120) : new Color(230, 80, 80), Type(UiType.Caption));
        }
    }

    private void DrawClock(SpriteBatch batch, Texture2D pixel, SpriteFont font) {
        var text = string.IsNullOrWhiteSpace(ClockText) ? "00:00" : ClockText;
        var size = Measure(font, text, Type(UiType.Title));
        var x = (Sidebar.X - size.X) / 2f;
        var box = new Rectangle((int)x - 14, 8, (int)size.X + 28, (int)size.Y + 12);
        Fill(batch, pixel, box, new Color(8, 14, 20, 220));
        UiPixel.Border(batch, pixel, box, UiTheme.Cyan, 1);
        Fill(batch, pixel, new Rectangle(box.X + 1, box.Y + 1, box.Width - 2, 1), new Color(94, 220, 255, 80));
        DrawText(batch, font, text, new Vector2(box.X + 14, box.Y + 5), UiTheme.CyanSoft, Type(UiType.Title));
        DrawSuperweaponClocks(batch, pixel, font, box.Bottom + 8);
    }

    private void DrawCountBadge(
        SpriteBatch batch,
        Texture2D pixel,
        SpriteFont font,
        Rectangle badge,
        int count,
        Color fill,
        Color ink) {
        if (count <= 0) {
            return;
        }

        var label = count > 99 ? "99+" : count.ToString();
        Fill(batch, pixel, badge, fill);
        UiPixel.Border(batch, pixel, badge, new Color(0, 0, 0, 180), 1);
        var size = Measure(font, label, Type(UiType.Caption));
        DrawText(
            batch,
            font,
            label,
            new Vector2(badge.X + (badge.Width - size.X) / 2f, badge.Y + (badge.Height - size.Y) / 2f),
            ink,
            Type(UiType.Caption));
    }

    private bool TabUnlocked(Ra2Tab tab) => tab switch {
        Ra2Tab.Buildings => BuildingsUnlocked,
        Ra2Tab.Defense => DefenseUnlocked,
        Ra2Tab.Infantry => InfantryUnlocked,
        Ra2Tab.Vehicles => VehiclesUnlocked,
        Ra2Tab.Superweapons => SuperweaponsUnlocked,
        _ => false
    };

    private float Type(float named) => named * _uiScale;

    private Rectangle VisibleSlot(Rectangle rect) {
        return Rectangle.Intersect(rect, _slotViewport);
    }

    private void DrawScroll(SpriteBatch batch, Texture2D pixel) {
        if (!UiDraw.TryScrollThumb(_scrollTrack, _scrollY, _slotViewport.Height, _slotViewport.Height + _maxScroll, out var thumb)) {
            return;
        }

        Fill(batch, pixel, _scrollTrack, UiTheme.BgRaised);
        UiPixel.Border(batch, pixel, _scrollTrack, UiTheme.Border, 1);
        var inner = new Rectangle(
            thumb.X + 1,
            thumb.Y + 1,
            Math.Max(1, thumb.Width - 2),
            Math.Max(1, thumb.Height - 2));
        Fill(batch, pixel, inner, _scrollDragging ? UiTheme.Cyan : UiTheme.CyanSoft);
    }

    private void DrawChromeButton(
        SpriteBatch batch,
        Texture2D pixel,
        SpriteFont font,
        IReadOnlyDictionary<string, Texture2D> textures,
        Rectangle rect,
        string label,
        string iconKey,
        bool on,
        bool hover) {
        var fill = on ? new Color(10, 48, 64) : hover ? new Color(48, 58, 70) : new Color(38, 46, 56);
        Fill(batch, pixel, rect, fill);
        Bevel(batch, pixel, rect, raised: !on);
        if (on || hover) {
            UiPixel.Border(batch, pixel, rect, on ? UiTheme.Cyan : UiTheme.CyanSoft, on ? 2 : 1);
        }

        if (iconKey.Length > 0 && textures.TryGetValue(iconKey, out var icon)) {
            var iconBox = new Rectangle(rect.X + 4, rect.Y + 4, Math.Min(22, rect.Height - 8), rect.Height - 8);
            batch.Draw(icon, Contain(icon.Width, icon.Height, iconBox), on ? Color.White : new Color(180, 210, 220));
        }

        var size = Measure(font, label, Type(UiType.Small));
        DrawText(batch, font, label, new Vector2(rect.X + (rect.Width - size.X) / 2f, rect.Y + (rect.Height - size.Y) / 2f), on ? UiTheme.CyanSoft : Color.White, Type(UiType.Small));
    }

    private static void DrawTab(
        SpriteBatch batch,
        Texture2D pixel,
        IReadOnlyDictionary<string, Texture2D> textures,
        Rectangle rect,
        string iconKey,
        bool on,
        bool unlocked,
        bool hover,
        bool alert = false,
        float time = 0f) {
        var fill = !unlocked ? new Color(22, 24, 28) : on ? new Color(16, 42, 56) : hover ? new Color(52, 60, 70) : new Color(40, 46, 54);
        if (alert && (int)(time * 6) % 2 == 0) {
            fill = on ? new Color(72, 22, 18) : new Color(96, 28, 22);
        }

        Fill(batch, pixel, rect, fill);
        Bevel(batch, pixel, rect, raised: unlocked && !on);
        if (alert || (unlocked && (on || hover))) {
            var pulse = alert && (int)(time * 6) % 2 == 0;
            UiPixel.Border(batch, pixel, rect, pulse ? new Color(255, 48, 32) : on ? UiTheme.Cyan : UiTheme.CyanSoft, pulse || on ? 2 : 1);
            if (on) {
                Fill(batch, pixel, new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, 2), new Color(0, 163, 255, 90));
            }
        }

        if (textures.TryGetValue(iconKey, out var icon)) {
            var dest = Contain(icon.Width, icon.Height, new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 6));
            var tint = !unlocked
                ? new Color(118, 152, 162)
                : alert && (int)(time * 6) % 2 == 0 ? Color.White
                : on ? Color.White
                : hover ? new Color(210, 245, 255)
                : new Color(170, 220, 230);
            batch.Draw(icon, dest, tint);
        }
    }

    private void DrawText(SpriteBatch batch, SpriteFont font, string text, Vector2 position, Color color, float scale) {
        if (Typeface is not null) {
            Typeface.Draw(batch, text, position, color, scale);
            return;
        }

        SpriteFontText.Draw(batch, font, text, position, color, scale, UiTypeface.TrackingPixels(scale));
    }

    private Vector2 Measure(SpriteFont font, string text, float scale) {
        return Typeface is not null
            ? Typeface.Measure(text, scale)
            : SpriteFontText.Measure(font, text, scale, UiTypeface.TrackingPixels(scale));
    }

    private string FitLabel(SpriteFont font, string text, int maxWidth, float scale) {
        if (Measure(font, text, scale).X <= maxWidth) {
            return text;
        }

        var cut = text;
        while (cut.Length > 0 && Measure(font, cut + "…", scale).X > maxWidth) {
            var next = Utf8Text.Retreat(cut, cut.Length);
            if (next <= 0) {
                return "…";
            }

            cut = cut[..next];
        }

        return cut + "…";
    }

    private static Rectangle SquareInside(Rectangle bounds) {
        var side = Math.Min(bounds.Width, bounds.Height);
        return new Rectangle(bounds.X + (bounds.Width - side) / 2, bounds.Y + (bounds.Height - side) / 2, side, side);
    }

    private static Rectangle Contain(int srcW, int srcH, Rectangle box) {
        if (srcW <= 0 || srcH <= 0) {
            return box;
        }

        var scale = Math.Min(box.Width / (float)srcW, box.Height / (float)srcH);
        var w = Math.Max(1, (int)(srcW * scale));
        var h = Math.Max(1, (int)(srcH * scale));
        return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }

    public readonly struct DiplomacyRow {
        public DiplomacyRow(int playerId, string name, bool allied, Color color) {
            PlayerId = playerId;
            Name = name;
            Allied = allied;
            Color = color;
        }

        public int PlayerId { get; }
        public string Name { get; }
        public bool Allied { get; }
        public Color Color { get; }
    }

    public readonly struct SwClockRow {
        public SwClockRow(string name, Color color, string time, bool ready) {
            Name = name;
            Color = color;
            Time = time;
            Ready = ready;
        }

        public string Name { get; }
        public Color Color { get; }
        public string Time { get; }
        public bool Ready { get; }
    }

    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle bounds, Color color) {
        UiPixel.Fill(batch, pixel, bounds, color);
    }

    private void DrawPowerBar(SpriteBatch batch, Texture2D pixel, Rectangle bar) {
        var track = new Rectangle(bar.X + 8, bar.Bottom - 16, bar.Width - 16, 10);
        Fill(batch, pixel, track, new Color(8, 10, 14));
        UiPixel.Border(batch, pixel, track, new Color(20, 24, 30), 1);
        var need = Math.Max(0, PowerRequired);
        var have = Math.Max(0, PowerProvided);
        var cap = Math.Max(1, Math.Max(need, have));
        var haveW = Math.Max(0, (int)((track.Width - 2) * (have / (float)cap)));
        if (haveW > 0) {
            var fill = PowerBarFill();
            if (LowPower) {
                var pulse = 0.55f + 0.45f * (0.5f + 0.5f * MathF.Sin(Time * 8f));
                fill = Color.Lerp(new Color(90, 12, 8), fill, pulse);
            }

            Fill(batch, pixel, new Rectangle(track.X + 1, track.Y + 1, haveW, track.Height - 2), fill);
        }

        if (need > 0 && need < cap) {
            var mark = track.X + 1 + (int)((track.Width - 2) * (need / (float)cap));
            Fill(batch, pixel, new Rectangle(mark, track.Y - 2, 2, track.Height + 4), Color.White);
        }
    }

    private Color PowerBarFill() {
        if (PowerRequired <= 0) {
            return new Color(48, 220, 140);
        }

        var ratio = PowerProvided / (float)PowerRequired;
        if (ratio < 1f) {
            return Color.Lerp(new Color(220, 24, 18), new Color(255, 160, 32), Math.Clamp(ratio, 0f, 1f));
        }

        if (ratio < 1.25f) {
            return new Color(255, 214, 64);
        }

        if (ratio < 1.8f) {
            return new Color(80, 220, 120);
        }

        return new Color(48, 210, 255);
    }

    private Color PowerColor() => PowerBarFill();

    private void DrawMinimapPlaceholder(
        SpriteBatch batch,
        Texture2D pixel,
        SpriteFont font,
        IReadOnlyDictionary<string, Texture2D> textures) {
        if (HasRadar && !LowPower) {
            return;
        }

        Fill(batch, pixel, MinimapBounds, new Color(6, 8, 12));
        if (HasRadar && LowPower && textures.TryGetValue("faction_emblem", out var emblem)) {
            var destBox = MinimapBounds;
            destBox.Inflate(-12, -12);
            var dest = Contain(emblem.Width, emblem.Height, destBox);
            var pulse = 0.7f + 0.3f * (0.5f + 0.5f * MathF.Sin(Time * 4f));
            batch.Draw(emblem, dest, Color.White * pulse);
            var label = "LOW POWER";
            var size = Measure(font, label, Type(UiType.Caption));
            DrawText(batch, font, label, new Vector2(MinimapBounds.X + (MinimapBounds.Width - size.X) / 2f, MinimapBounds.Bottom - size.Y - 6), new Color(255, 80, 48), Type(UiType.Caption));
            return;
        }

        var off = HasRadar ? "RADAR OFFLINE" : "NO RADAR";
        var offSize = Measure(font, off, Type(UiType.Small));
        DrawText(
            batch,
            font,
            off,
            new Vector2(MinimapBounds.X + (MinimapBounds.Width - offSize.X) / 2f, MinimapBounds.Y + (MinimapBounds.Height - offSize.Y) / 2f),
            new Color(120, 140, 150),
            Type(UiType.Small));
    }

    private void DrawSuperweaponClocks(SpriteBatch batch, Texture2D pixel, SpriteFont font, int top) {
        if (SuperweaponClocks.Count == 0) {
            return;
        }

        var y = top;
        foreach (var row in SuperweaponClocks) {
            var label = row.Ready ? row.Name + "  READY" : row.Name + "  " + row.Time;
            var size = Measure(font, label, Type(UiType.Small));
            var box = new Rectangle((Sidebar.X - (int)size.X) / 2 - 16, y, (int)size.X + 32, (int)size.Y + 10);
            Fill(batch, pixel, box, new Color(8, 12, 18, 230));
            UiPixel.Border(batch, pixel, box, row.Color, 2);
            Fill(batch, pixel, new Rectangle(box.X, box.Y, 6, box.Height), row.Color);
            var ink = row.Ready && (int)(Time * 5) % 2 == 0 ? Color.White : Color.Lerp(row.Color, Color.White, 0.55f);
            DrawText(batch, font, label, new Vector2(box.X + 14, box.Y + 4), ink, Type(UiType.Small));
            y = box.Bottom + 4;
        }
    }

    private void DrawPauseBanner(SpriteBatch batch, SpriteFont font, Rectangle rect, HudPauseKind kind) {
        var banner = HudPauseCopy.Banner(kind);
        if (string.IsNullOrWhiteSpace(banner)) {
            return;
        }

        var scale = Type(UiType.Caption);
        var color = kind == HudPauseKind.Standby ? new Color(255, 214, 96) : new Color(255, 96, 64);
        var lines = banner.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var fitted = new string[lines.Length];
        var heights = new float[lines.Length];
        var totalH = 0f;
        for (var i = 0; i < lines.Length; i++) {
            fitted[i] = FitLabel(font, lines[i].Trim(), rect.Width - 8, scale);
            heights[i] = Measure(font, fitted[i], scale).Y;
            totalH += heights[i];
        }

        var y = rect.Y + (rect.Height - totalH) / 2f - 2;
        for (var i = 0; i < fitted.Length; i++) {
            var size = Measure(font, fitted[i], scale);
            DrawText(batch, font, fitted[i], new Vector2(rect.X + (rect.Width - size.X) / 2f, y), color, scale);
            y += heights[i];
        }
    }

    private static void DrawCameoClock(SpriteBatch batch, Texture2D pixel, Rectangle dest, float revealed) {
        var cx = dest.X + dest.Width / 2f;
        var cy = dest.Y + dest.Height / 2f;
        var radius = Math.Max(dest.Width, dest.Height) * 0.72f;
        const int slices = 28;
        var start = (int)MathF.Floor(revealed * slices);
        for (var i = start; i < slices; i++) {
            var a0 = -MathF.PI / 2f + i * (MathF.PI * 2f / slices);
            var a1 = a0 + MathF.PI * 2f / slices;
            var p0 = new Vector2(cx + MathF.Cos(a0) * radius, cy + MathF.Sin(a0) * radius);
            var p1 = new Vector2(cx + MathF.Cos(a1) * radius, cy + MathF.Sin(a1) * radius);
            DrawTri(batch, pixel, new Vector2(cx, cy), p0, p1, new Color(0, 0, 0, 170));
        }
    }

    private static void DrawTri(SpriteBatch batch, Texture2D pixel, Vector2 a, Vector2 b, Vector2 c, Color color) {
        DrawSeg(batch, pixel, a, b, color);
        DrawSeg(batch, pixel, b, c, color);
        DrawSeg(batch, pixel, c, a, color);
        var mid = (a + b + c) / 3f;
        batch.Draw(pixel, new Rectangle((int)mid.X - 1, (int)mid.Y - 1, 3, 3), color);
    }

    private static void DrawSeg(SpriteBatch batch, Texture2D pixel, Vector2 a, Vector2 b, Color color) {
        var d = b - a;
        var len = d.Length();
        if (len < 1f) {
            return;
        }

        batch.Draw(pixel, a, null, color, MathF.Atan2(d.Y, d.X), Vector2.Zero, new Vector2(len, 3f), SpriteEffects.None, 0f);
    }

    private static void Bevel(SpriteBatch batch, Texture2D pixel, Rectangle bounds, bool raised) {
        var hi = raised ? new Color(92, 102, 114, 220) : new Color(10, 12, 14, 220);
        var lo = raised ? new Color(10, 12, 14, 220) : new Color(80, 90, 102, 180);
        Fill(batch, pixel, new Rectangle(bounds.X, bounds.Y, bounds.Width, 1), hi);
        Fill(batch, pixel, new Rectangle(bounds.X, bounds.Y, 1, bounds.Height), hi);
        Fill(batch, pixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), lo);
        Fill(batch, pixel, new Rectangle(bounds.Right - 1, bounds.Y, 1, bounds.Height), lo);
    }

    private static void RecessedWell(SpriteBatch batch, Texture2D pixel, Rectangle bounds) {
        Fill(batch, pixel, bounds, new Color(10, 12, 16, 230));
        Bevel(batch, pixel, bounds, raised: false);
    }

    private static void FillMetal(SpriteBatch batch, Texture2D pixel, Texture2D? metal, Rectangle dest, Color fallback) {
        if (metal is null || dest.Width <= 0 || dest.Height <= 0) {
            Fill(batch, pixel, dest, fallback);
            return;
        }

        for (var y = dest.Y; y < dest.Bottom; y += metal.Height) {
            for (var x = dest.X; x < dest.Right; x += metal.Width) {
                var w = Math.Min(metal.Width, dest.Right - x);
                var h = Math.Min(metal.Height, dest.Bottom - y);
                batch.Draw(metal, new Rectangle(x, y, w, h), new Rectangle(0, 0, w, h), Color.White);
            }
        }
    }
}
