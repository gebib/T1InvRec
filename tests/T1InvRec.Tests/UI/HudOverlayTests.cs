using T1InvRec.Data.Input;
using T1InvRec.UI.HUD;

namespace T1InvRec.Tests.UI;

public sealed class HudOverlayTests {
    private static IReadOnlyList<HudSlot> Slots(int count) {
        return Enumerable.Range(0, count).Select(i => new HudSlot {
            Id = "produce:" + i,
            Label = "Item " + i,
            IconKey = "icon"
        }).ToList();
    }

    [Fact]
    public void Tabs_AreSquareEnoughForEmblems() {
        var hud = new HudOverlay { Slots = Slots(4) };
        hud.Layout(1920, 1080, 1f);
        var tabs = hud.TabRects.Where(t => t.Width > 0).ToList();
        Assert.Equal(5, tabs.Count);
        foreach (var tab in tabs) {
            Assert.True(tab.Height >= 52);
            Assert.True(tab.Width >= 48);
        }
    }

    [Fact]
    public void SuperweaponTab_StaysVisibleWhenLocked() {
        var hud = new HudOverlay { Slots = Slots(2), SuperweaponsUnlocked = false };
        hud.Layout(1920, 1080, 1f);
        Assert.True(hud.TabRects[4].Width > 0);
    }

    [Fact]
    public void TabReady_HasASlotForEachTab() {
        var hud = new HudOverlay();
        Assert.Equal(5, hud.TabReady.Length);
        hud.TabReady[0] = true;
        hud.TabReady[4] = true;
        Assert.True(hud.TabReady[0]);
        Assert.True(hud.TabReady[4]);
        Assert.False(hud.TabReady[1]);
    }

    [Fact]
    public void Grid_StaysShortWhenFewOptions() {
        var hud = new HudOverlay { Slots = Slots(4) };
        hud.Layout(1920, 1080, 1f);
        Assert.True(hud.Sidebar.Height < 1080);
        Assert.False(hud.ShowsScroll);
        Assert.Equal(336, hud.SidebarWidth);
    }

    [Fact]
    public void Grid_ScrollsAt1080pWhenFullThenClearsOnTallerWindow() {
        var hud = new HudOverlay { Slots = Slots(14) };
        hud.Layout(1920, 1080, 1f);
        Assert.True(hud.ShowsScroll);
        Assert.Equal(1080, hud.Sidebar.Height);

        hud.Layout(1920, 1600, 1f);
        Assert.False(hud.ShowsScroll);
        Assert.True(hud.Sidebar.Height < 1600);
    }

    [Fact]
    public void SidebarWidth_DoesNotChangeWithWindowSize() {
        var hud = new HudOverlay { Slots = Slots(8) };
        hud.Layout(1920, 1080, 1f);
        var width = hud.SidebarWidth;
        hud.Layout(2560, 1440, 1f);
        Assert.Equal(width, hud.SidebarWidth);
        hud.Layout(2560, 1440, 1440 / 1080f);
        Assert.True(hud.SidebarWidth > width);
    }

    [Fact]
    public void ScrollBy_MovesOffsetWhenOverflowing() {
        var hud = new HudOverlay { Slots = Slots(14) };
        hud.Layout(1920, 1080, 1f);
        Assert.True(hud.WantsWheel(new Microsoft.Xna.Framework.Point(hud.Sidebar.X + 20, hud.Sidebar.Bottom - 40)));
        hud.ScrollBy(-120);
        hud.Layout(1920, 1080, 1f);
        Assert.True(hud.ShowsScroll);
    }

    [Fact]
    public void Grid_KeepsLargestCategoryHeightWhenTabHasFewerSlots() {
        var hud = new HudOverlay { Slots = Slots(8), SlotCapacity = 8 };
        hud.Layout(1920, 1080, 1f);
        var tall = hud.Sidebar.Height;
        hud.Slots = Slots(2);
        hud.Layout(1920, 1080, 1f);
        Assert.Equal(tall, hud.Sidebar.Height);
        Assert.False(hud.ShowsScroll);
    }

    [Fact]
    public void Minimap_IgnoresClickWhenWindowInactive() {
        var previous = InputListen.WindowActive;
        try {
            var hud = new HudOverlay { Slots = Slots(2) };
            hud.Layout(1920, 1080, 1f);
            var clicked = 0;
            hud.MinimapClicked += (_, _) => clicked++;
            var pos = new Microsoft.Xna.Framework.Point(hud.MinimapBounds.Center.X, hud.MinimapBounds.Center.Y);
            InputListen.WindowActive = true;
            hud.Update(pos, true);
            InputListen.WindowActive = false;
            hud.Update(pos, false);
            Assert.Equal(0, clicked);
        } finally {
            InputListen.WindowActive = previous;
        }
    }

    [Fact]
    public void Minimap_AcceptsClickWhenWindowActive() {
        var previous = InputListen.WindowActive;
        try {
            InputListen.WindowActive = true;
            var hud = new HudOverlay { Slots = Slots(2), HasRadar = true };
            hud.Layout(1920, 1080, 1f);
            var clicked = 0;
            hud.MinimapClicked += (_, _) => clicked++;
            var pos = new Microsoft.Xna.Framework.Point(hud.MinimapBounds.Center.X, hud.MinimapBounds.Center.Y);
            hud.Update(pos, true);
            hud.Update(pos, false);
            Assert.Equal(1, clicked);
        } finally {
            InputListen.WindowActive = previous;
        }
    }
}
