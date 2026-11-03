using System.Text.Json;
using System.Text.RegularExpressions;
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
        "ui.bind.toggle_terminal",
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

    private static readonly HashSet<string> OptionsLoanwords = new(StringComparer.Ordinal) {
        "Audio",
        "V-Sync",
        "Ultra",
        "SFX",
        "General"
    };

    private static readonly Regex SourceKey = new(
        """(?:\.T|Get)\(\s*"(?<key>[^"]+)" """,
        RegexOptions.Compiled);

    private static IReadOnlyDictionary<string, string> LoadStrings(string locale) {
        var path = Path.Combine(TestPaths.ContentRoot, "Localization", locale, "strings.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in doc.RootElement.GetProperty("strings").EnumerateObject()) {
            map[property.Name] = property.Value.GetString() ?? "";
        }

        return map;
    }

    private static IEnumerable<string> SourceLookupKeys() {
        var src = Path.GetFullPath(Path.Combine(TestPaths.ContentRoot, "..", "..", "src"));
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories)) {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)) {
                continue;
            }

            foreach (Match match in SourceKey.Matches(File.ReadAllText(file))) {
                var key = match.Groups["key"].Value;
                if (key.StartsWith("ui.", StringComparison.Ordinal)
                    || key.StartsWith("mission.", StringComparison.Ordinal)
                    || key.StartsWith("map.", StringComparison.Ordinal)
                    || key.StartsWith("faction.", StringComparison.Ordinal)) {
                    keys.Add(key);
                }
            }
        }

        return keys;
    }

    private static IEnumerable<string> LoadAllKeys(string path) {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var property in doc.RootElement.GetProperty("strings").EnumerateObject()) {
            yield return property.Name;
        }
    }

    /// <summary>
    ///     New menu/HUD features must ship a string-table key. A hardcoded English
    ///     label in source will not show up here — add T("ui....") and the key in en.
    /// </summary>
    [Fact]
    public void SourceLookupKeys_ExistInEnglishTable() {
        var en = LocalizationTable.FromJson(File.ReadAllText(Path.Combine(TestPaths.ContentRoot, "Localization", "en", "strings.json")));
        var missing = new List<string>();
        foreach (var key in SourceLookupKeys()) {
            if (!en.TryGet(key, out var value) || string.IsNullOrWhiteSpace(value)) {
                missing.Add(key);
            }
        }

        Assert.True(missing.Count == 0, "Source T()/Get() keys missing from en/strings.json:\n" + string.Join("\n", missing));
    }

    /// <summary>
    ///     Menu option copy must be translated, not left as the English fill-in.
    ///     Loanwords (V-Sync, Ultra, Audio) may stay.
    /// </summary>
    [Fact]
    public void OptionsKeys_AreTranslatedInEveryLocale() {
        var en = LoadStrings("en");
        var leftovers = new List<string>();
        foreach (var locale in LocaleCatalog.All) {
            if (locale.Code == LocaleCatalog.English) {
                continue;
            }

            var table = LoadStrings(locale.Code);
            foreach (var (key, english) in en) {
                if (!key.StartsWith("ui.options.", StringComparison.Ordinal)) {
                    continue;
                }

                if (OptionsLoanwords.Contains(english)) {
                    continue;
                }

                if (!table.TryGetValue(key, out var value)) {
                    leftovers.Add($"{locale.Code} missing {key}");
                    continue;
                }

                if (string.Equals(value, english, StringComparison.Ordinal)) {
                    leftovers.Add($"{locale.Code} still English {key}");
                }
            }
        }

        Assert.True(leftovers.Count == 0, string.Join("\n", leftovers));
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
