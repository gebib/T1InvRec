using T1InvRec.Data.Localization;
using T1InvRec.Data.Loading;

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
    public void EnglishTable_CoversPt05AndPt06Labels() {
        var path = Path.Combine(TestPaths.ContentRoot, "Localization", "en", "strings.json");
        var table = LocalizationTable.FromJson(File.ReadAllText(path));
        foreach (var key in RequiredKeys) {
            Assert.True(table.TryGet(key, out var value), $"Missing English key {key}");
            Assert.False(string.IsNullOrWhiteSpace(value), $"Empty English key {key}");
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
