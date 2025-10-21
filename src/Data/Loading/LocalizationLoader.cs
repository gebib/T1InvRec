namespace T1InvRec.Data.Localization;

/// <summary>
///     Loads string tables from <c>content/T1InvRec/Localization/{locale}/strings.json</c>.
/// </summary>
public sealed class LocalizationLoader {
    public LocalizationTable LoadFromDirectory(string localizationRoot, string localeCode) {
        var path = Path.Combine(localizationRoot, localeCode, "strings.json");
        if (!File.Exists(path)) {
            return LocalizationTable.Empty(localeCode);
        }

        var json = File.ReadAllText(path);
        return LocalizationTable.FromJson(json);
    }

    public IReadOnlyDictionary<string, LocalizationTable> LoadAll(string localizationRoot) {
        var tables = new Dictionary<string, LocalizationTable>(StringComparer.OrdinalIgnoreCase);

        foreach (var locale in LocaleCatalog.All) {
            tables[locale.Code] = LoadFromDirectory(localizationRoot, locale.Code);
        }

        return tables;
    }
}
