using T1InvRec.Data.Localization;
using T1InvRec.UI.Core;

namespace T1InvRec.UI.Localization;

/// <summary>
///     Resolves localized strings for player-facing UI screens.
/// </summary>
public static class UiLocalizationBridge {
    private static ILocalizationService? _runtimeService;
    private static LocalizationService? _previewService;

    public static string CurrentLocale => ActiveService.CurrentLocale;

    private static ILocalizationService ActiveService => _runtimeService ?? (_previewService ??= CreatePreviewService());

    public static event Action<string>? LocaleChanged;

    public static void Initialize(ILocalizationService localization) {
        if (_runtimeService is not null) {
            _runtimeService.LocaleChanged -= ForwardLocaleChanged;
        }

        _runtimeService = localization;
        _runtimeService.LocaleChanged += ForwardLocaleChanged;
        SyncTypeLocale(_runtimeService.CurrentLocale);
    }

    public static void EnsureReady() {
        _ = ActiveService;
        SyncTypeLocale(CurrentLocale);
    }

    public static bool TrySetLocale(string localeCode) {
        if (!ActiveService.TrySetLocale(localeCode)) {
            return false;
        }

        SyncTypeLocale(localeCode);
        if (_runtimeService is null) {
            LocaleChanged?.Invoke(localeCode);
        }

        return true;
    }

    public static string Get(string key) {
        return ActiveService.Get(key);
    }

    public static string Get(string key, params object[] args) {
        return ActiveService.Get(key, args);
    }

    private static LocalizationService CreatePreviewService() {
        foreach (var root in GetCandidateLocalizationRoots()) {
            if (!Directory.Exists(root)) {
                continue;
            }

            var loader = new LocalizationLoader();
            var tables = loader.LoadAll(root);
            if (tables.Values.Any(t => t.TryGet("ui.menu.welcome", out _))) {
                return new LocalizationService(tables, LocaleCatalog.Default);
            }
        }

        return new LocalizationService(BuildEmbeddedFallbackTables(), LocaleCatalog.Default);
    }

    private static IEnumerable<string> GetCandidateLocalizationRoots() {
        yield return Path.Combine(AppContext.BaseDirectory, "content", "T1InvRec", "Localization");
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "content", "T1InvRec", "Localization"));
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "content", "T1InvRec", "Localization"));
        yield return Path.GetFullPath("content/T1InvRec/Localization");
    }

    private static IReadOnlyDictionary<string, LocalizationTable> BuildEmbeddedFallbackTables() {
        return new Dictionary<string, LocalizationTable>(StringComparer.OrdinalIgnoreCase) {
            [LocaleCatalog.English] = LocalizationTable.FromJson("""
                                                                 {"locale":"en","strings":{"ui.menu.welcome":"Welcome!\nT1InvRec Detected!"}}
                                                                 """),
            [LocaleCatalog.ChineseSimplified] = LocalizationTable.FromJson("""
                                                                           {"locale":"zh-Hans","strings":{"ui.menu.welcome":"欢迎！\n已检测到 T1InvRec！"}}
                                                                           """),
            [LocaleCatalog.Russian] = LocalizationTable.FromJson("""
                                                                 {"locale":"ru","strings":{"ui.menu.welcome":"Добро пожаловать!\nT1InvRec обнаружен!"}}
                                                                 """),
            [LocaleCatalog.German] = LocalizationTable.FromJson("""
                                                                {"locale":"de","strings":{"ui.menu.welcome":"Willkommen!\nT1InvRec erkannt!"}}
                                                                """),
            [LocaleCatalog.Portuguese] = LocalizationTable.FromJson("""
                                                                    {"locale":"pt-BR","strings":{"ui.menu.welcome":"Bem-vindo!\nT1InvRec detetado!"}}
                                                                    """),
            [LocaleCatalog.Spanish] = LocalizationTable.FromJson("""
                                                                 {"locale":"es","strings":{"ui.menu.welcome":"¡Bienvenido!\n¡T1InvRec detectado!"}}
                                                                 """),
            [LocaleCatalog.French] = LocalizationTable.FromJson("""
                                                                {"locale":"fr","strings":{"ui.menu.welcome":"Bienvenue !\nT1InvRec détecté !"}}
                                                                """),
            [LocaleCatalog.Japanese] = LocalizationTable.FromJson("""
                                                                  {"locale":"ja","strings":{"ui.menu.welcome":"ようこそ！\nT1InvRec を検出しました！"}}
                                                                  """),
            [LocaleCatalog.Korean] = LocalizationTable.FromJson("""
                                                                {"locale":"ko","strings":{"ui.menu.welcome":"환영합니다!\nT1InvRec를 감지했습니다!"}}
                                                                """),
            [LocaleCatalog.Polish] = LocalizationTable.FromJson("""
                                                                {"locale":"pl","strings":{"ui.menu.welcome":"Witamy!\nWykryto T1InvRec!"}}
                                                                """),
            [LocaleCatalog.Italian] = LocalizationTable.FromJson("""
                                                                 {"locale":"it","strings":{"ui.menu.welcome":"Benvenuto!\nT1InvRec rilevato!"}}
                                                                 """),
            [LocaleCatalog.Turkish] = LocalizationTable.FromJson("""
                                                                 {"locale":"tr","strings":{"ui.menu.welcome":"Hoş geldiniz!\nT1InvRec algılandı!"}}
                                                                 """),
            [LocaleCatalog.Czech] = LocalizationTable.FromJson("""
                                                               {"locale":"cs","strings":{"ui.menu.welcome":"Vítejte!\nT1InvRec detekován!"}}
                                                               """),
            [LocaleCatalog.Ukrainian] = LocalizationTable.FromJson("""
                                                                   {"locale":"uk","strings":{"ui.menu.welcome":"Ласкаво просимо!\nT1InvRec виявлено!"}}
                                                                   """)
        };
    }

    private static void ForwardLocaleChanged(string localeCode) {
        SyncTypeLocale(localeCode);
        LocaleChanged?.Invoke(localeCode);
    }

    private static void SyncTypeLocale(string localeCode) {
        UiType.ActiveLocale = localeCode;
    }
}
