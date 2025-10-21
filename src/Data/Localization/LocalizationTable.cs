using System.Text.Json;

namespace T1InvRec.Data.Localization;

/// <summary>
///     Immutable key/value string table for one locale.
/// </summary>
public sealed class LocalizationTable {
    private readonly Dictionary<string, string> _strings;

    private LocalizationTable(string localeCode, Dictionary<string, string> strings) {
        LocaleCode = localeCode;
        _strings = strings;
    }

    public string LocaleCode { get; }

    public static LocalizationTable Empty(string localeCode) {
        return new LocalizationTable(localeCode, new Dictionary<string, string>(StringComparer.Ordinal));
    }

    public static LocalizationTable FromJson(string json) {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        var locale = root.TryGetProperty("locale", out var localeElement)
            ? localeElement.GetString() ?? LocaleCatalog.Default
            : LocaleCatalog.Default;

        var strings = new Dictionary<string, string>(StringComparer.Ordinal);
        if (root.TryGetProperty("strings", out var stringsElement)) {
            foreach (var property in stringsElement.EnumerateObject()) {
                strings[property.Name] = property.Value.GetString() ?? string.Empty;
            }
        }

        return new LocalizationTable(locale, strings);
    }

    public bool TryGet(string key, out string value) {
        return _strings.TryGetValue(key, out value!);
    }

    public string GetOrKey(string key) {
        return _strings.TryGetValue(key, out var value) ? value : key;
    }
}
