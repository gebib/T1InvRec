using T1InvRec.Data.Localization;

namespace T1InvRec.Tests.Data;

public sealed class LocalizationServiceTests {
    private static LocalizationService CreateService(string initialLocale = LocaleCatalog.English) {
        var en = LocalizationTable.FromJson("""
                                            {
                                              "locale": "en",
                                              "strings": {
                                                "ui.menu.play": "Play",
                                                "ui.greeting": "Hello {0}"
                                              }
                                            }
                                            """);

        var de = LocalizationTable.FromJson("""
                                            {
                                              "locale": "de",
                                              "strings": {
                                                "ui.menu.play": "Spielen"
                                              }
                                            }
                                            """);

        var tables = new Dictionary<string, LocalizationTable>(StringComparer.OrdinalIgnoreCase) {
            [LocaleCatalog.English] = en,
            [LocaleCatalog.German] = de
        };

        return new LocalizationService(tables, initialLocale);
    }

    [Fact] public void Get_ReturnsCurrentLocaleString() {
        var service = CreateService(LocaleCatalog.German);
        Assert.Equal("Spielen", service.Get("ui.menu.play"));
    }

    [Fact] public void Get_FallsBackToEnglish_WhenKeyMissingInCurrentLocale() {
        var service = CreateService(LocaleCatalog.German);
        Assert.Equal("Hello {0}", service.Get("ui.greeting"));
    }

    [Fact] public void TrySetLocale_RaisesLocaleChanged() {
        var service = CreateService();
        string? changed = null;
        service.LocaleChanged += code => changed = code;

        Assert.True(service.TrySetLocale(LocaleCatalog.German));
        Assert.Equal(LocaleCatalog.German, service.CurrentLocale);
        Assert.Equal(LocaleCatalog.German, changed);
    }

    [Fact] public void TrySetLocale_RejectsUnsupportedLocale() {
        var service = CreateService();
        Assert.False(service.TrySetLocale("ar"));
        Assert.Equal(LocaleCatalog.English, service.CurrentLocale);
    }

    [Fact] public void SupportedLocales_IncludesAllDocumentedLanguages() {
        var service = CreateService();
        var codes = service.SupportedLocales.Select(l => l.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains(LocaleCatalog.English, codes);
        Assert.Contains(LocaleCatalog.ChineseSimplified, codes);
        Assert.Contains(LocaleCatalog.Russian, codes);
        Assert.Contains(LocaleCatalog.German, codes);
        Assert.Contains(LocaleCatalog.Spanish, codes);
        Assert.Contains(LocaleCatalog.Portuguese, codes);
        Assert.Contains(LocaleCatalog.French, codes);
        Assert.Contains(LocaleCatalog.Japanese, codes);
        Assert.Contains(LocaleCatalog.Korean, codes);
        Assert.Contains(LocaleCatalog.Polish, codes);
        Assert.Contains(LocaleCatalog.Italian, codes);
        Assert.Contains(LocaleCatalog.Turkish, codes);
        Assert.Contains(LocaleCatalog.Czech, codes);
        Assert.Contains(LocaleCatalog.Ukrainian, codes);
        Assert.Equal(14, LocaleCatalog.All.Count);
    }
}
