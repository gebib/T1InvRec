using System.Text.Json;
using T1InvRec.Data.Localization;
using T1InvRec.Data.Loading;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.Data;

public sealed class MenuStringCoverageTests {
    private static readonly string[] RequiredKeys = [
        "ui.menu.campaigns",
        "ui.menu.single_player",
        "ui.menu.skirmish",
        "ui.menu.multiplayer",
        "ui.menu.options",
        "ui.menu.credits",
        "ui.menu.intel",
        "ui.menu.quit",
        "ui.menu.profile",
        "ui.mp.quick",
        "ui.mp.custom",
        "ui.mp.lan",
        "ui.mp.replays",
        "ui.mp.profile",
        "ui.hud.credits",
        "ui.hud.ore",
        "ui.hud.water",
        "ui.hud.specimens",
        "ui.hud.geo",
        "ui.hud.power",
        "ui.hud.pause",
        "ui.pause.exit_menu",
        "ui.loading.default",
        "ui.terminal.title",
        "mission.naaf.m01.title",
        "ui.options.tab.menu",
        "ui.skirmish.difficulty.extinction_event",
        "ui.skirmish.slot_you",
    ];

    [Fact]
    public void EveryLocale_HasEveryEnglishKey() {
        var enPath = Path.Combine(TestPaths.ContentRoot, "Localization", "en", "strings.json");
        var keys = RequiredKeys
            .Concat(LoadAllKeys(enPath))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        foreach (var locale in LocaleCatalog.All) {
            var path = Path.Combine(TestPaths.ContentRoot, "Localization", locale.Code, "strings.json");
            Assert.True(File.Exists(path), $"Missing strings file for {locale.Code}");
            var table = LocalizationTable.FromJson(File.ReadAllText(path));
            foreach (var key in keys) {
                Assert.True(table.TryGet(key, out var value), $"{locale.Code} missing {key}");
                Assert.False(string.IsNullOrWhiteSpace(value), $"{locale.Code} empty {key}");
            }
        }
    }

    [Fact]
    public void GlobeLocales_TranslatePlayerFacingCopy_ButKeepBrandEnglish() {
        var en = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "en", "strings.json")));
        var de = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "de", "strings.json")));
        var zh = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "zh-Hans", "strings.json")));
        var ja = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "ja", "strings.json")));
        var ko = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "ko", "strings.json")));
        var pl = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "pl", "strings.json")));
        var uk = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "uk", "strings.json")));

        Assert.True(en.TryGet("ui.menu.single_player", out var enSingle));
        Assert.True(de.TryGet("ui.menu.single_player", out var deSingle));
        Assert.True(zh.TryGet("ui.menu.single_player", out var zhSingle));
        Assert.True(ja.TryGet("ui.menu.single_player", out var jaSingle));
        Assert.True(ko.TryGet("ui.menu.single_player", out var koSingle));
        Assert.True(pl.TryGet("ui.menu.single_player", out var plSingle));
        Assert.True(uk.TryGet("ui.menu.single_player", out var ukSingle));
        Assert.Equal("Single Player", enSingle);
        Assert.Equal("Einzelspieler", deSingle);
        Assert.Equal("单人游戏", zhSingle);
        Assert.Equal("シングルプレイヤー", jaSingle);
        Assert.Equal("싱글 플레이", koSingle);
        Assert.Equal("Gra jednoosobowa", plSingle);
        Assert.Equal("Одиночна гра", ukSingle);

        Assert.True(de.TryGet("ui.chrome.logo", out var deLogo));
        Assert.True(zh.TryGet("ui.chrome.logo", out var zhLogo));
        Assert.True(ja.TryGet("ui.chrome.logo", out var jaLogo));
        Assert.Equal("T1INVREC", deLogo);
        Assert.Equal("T1INVREC", zhLogo);
        Assert.Equal("T1INVREC", jaLogo);
        Assert.Equal("T1INVREC", UiBrand.Studio);
    }

    private static IEnumerable<string> LoadAllKeys(string path) {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var property in doc.RootElement.GetProperty("strings").EnumerateObject()) {
            yield return property.Name;
        }
    }

    [Fact]
    public void DisplayNameKeys_ResolveInEnglish() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var table = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "en", "strings.json")));
        foreach (var building in pack.Registry.Buildings.Values) {
            Assert.True(table.TryGet(building.DisplayNameKey, out _), building.DisplayNameKey);
        }

        foreach (var unit in pack.Registry.Units.Values) {
            Assert.True(table.TryGet(unit.DisplayNameKey, out _), unit.DisplayNameKey);
        }
    }
}
