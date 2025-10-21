using System.Text.Json;
using T1InvRec.Data.Localization;

namespace T1InvRec.Tests.Data;

public sealed class SpriteFontPolicyTests {
    [Fact] public void WelcomeStrings_UseOnlySupportedGlyphs() {
        var root = ResolveLocalizationRoot();
        var failures = new List<string>();

        foreach (var locale in LocaleCatalog.All) {
            var path = Path.Combine(root, locale.Code, "strings.json");
            Assert.True(File.Exists(path), $"Missing strings file for {locale.Code}");

            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var welcome = document.RootElement.GetProperty("strings").GetProperty("ui.menu.welcome").GetString()!;

            var unsupported = SpriteFontPolicy.FindUnsupportedCharacters(welcome);
            if (unsupported.Count > 0) {
                failures.Add($"{locale.Code}: {FormatUnsupported(unsupported)}");
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact] public void LocaleNativeNames_UseOnlySupportedGlyphs() {
        var failures = LocaleCatalog.All
            .Select(locale => (locale.Code, Unsupported: SpriteFontPolicy.FindUnsupportedCharacters(locale.NativeName)))
            .Where(pair => pair.Unsupported.Count > 0)
            .Select(pair => $"{pair.Code}: {FormatUnsupported(pair.Unsupported)}")
            .ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static string FormatUnsupported(IReadOnlyList<(char Character, int CodePoint)> unsupported) {
        return string.Join(", ", unsupported.Select(pair => $"U+{pair.CodePoint:X4}"));
    }

    private static string ResolveLocalizationRoot() {
        var candidates = new[] {
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "content", "T1InvRec", "Localization")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "content", "T1InvRec", "Localization")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "content", "T1InvRec", "Localization"))
        };

        foreach (var candidate in candidates) {
            if (Directory.Exists(candidate)) {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("Could not locate content/T1InvRec/Localization for tests.");
    }
}
