using System.Text.Json;
using T1InvRec.Tests;
using T1InvRec.UI.Core;
using T1InvRec.UI.Menus;
using T1InvRec.UI.Widgets;

namespace T1InvRec.Tests.UI;

public sealed class MenuChromeTests {
    [Fact]
    public void AtlasButton_StateFrames_MatchNativeMainMenuSize() {
        var path = Path.Combine(TestPaths.ContentRoot, "UI", "Menus", "atl_ui_buttons.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var frames = doc.RootElement.GetProperty("frames");
        string[] names = ["normal", "hover", "pressed", "disabled", "locked"];
        foreach (var name in names) {
            var frame = frames.GetProperty(name);
            Assert.Equal(UiTheme.AtlasButtonWidth, frame.GetProperty("w").GetInt32());
            Assert.Equal(UiTheme.AtlasButtonHeight, frame.GetProperty("h").GetInt32());
        }

        Assert.Equal("hover", UiButton.AtlasFrameName(UiControlState.Hover));
        Assert.Equal("pressed", UiButton.AtlasFrameName(UiControlState.Active));
        Assert.Equal("locked", UiButton.AtlasFrameName(UiControlState.Locked));
    }

    [Fact]
    public void FriendsButton_IsLeftOfGlobe() {
        Assert.True(MenuChrome.FriendsBounds.X < MenuChrome.GlobeBounds.X);
        Assert.True(MenuChrome.FriendsBounds.Right <= MenuChrome.GlobeBounds.X);
    }

    [Fact]
    public void BrandLockup_IsNotALocalizationKey() {
        Assert.Equal("T1INVREC", UiBrand.Wordmark);
        Assert.Equal("T1INVREC", UiBrand.Tagline);
        Assert.Equal("T1INVREC", UiBrand.Studio);
    }

    [Fact]
    public void SuperweaponIcons_AreShipped() {
        foreach (var name in new[] {
            "AntimatterAnnihilator.png",
            "TempestGenerator.png",
            "TsarDevastator.png",
            "SwarmProtocol.png",
            "GravityInverter.png",
            "EventHorizonWeapon.png"
        }) {
            var path = Path.Combine(TestPaths.ContentRoot, "UI", "Superweapons", name);
            Assert.True(File.Exists(path), path);
            Assert.True(new FileInfo(path).Length > 1000);
        }
    }
}
