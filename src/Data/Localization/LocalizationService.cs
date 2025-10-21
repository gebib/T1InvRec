namespace T1InvRec.Data.Localization;

/// <summary>
///     Runtime localization service — thread-safe locale switching and key lookup.
/// </summary>
public sealed class LocalizationService : ILocalizationService {
    private readonly object _gate = new();
    private readonly IReadOnlyDictionary<string, LocalizationTable> _tables;
    private string _currentLocale;

    public LocalizationService(IReadOnlyDictionary<string, LocalizationTable> tables, string? initialLocale = null) {
        _tables = tables;
        _currentLocale = NormalizeLocale(initialLocale) ?? LocaleCatalog.Default;
    }

    public string CurrentLocale {
        get {
            lock (_gate) {
                return _currentLocale;
            }
        }
    }

    public IReadOnlyList<LocaleInfo> SupportedLocales => LocaleCatalog.All;

    public event Action<string>? LocaleChanged;

    public bool TrySetLocale(string localeCode) {
        var normalized = NormalizeLocale(localeCode);
        if (normalized is null || !_tables.ContainsKey(normalized)) {
            return false;
        }

        lock (_gate) {
            if (string.Equals(_currentLocale, normalized, StringComparison.OrdinalIgnoreCase)) {
                return true;
            }

            _currentLocale = normalized;
        }

        LocaleChanged?.Invoke(normalized);
        return true;
    }

    public string Get(string key) {
        lock (_gate) {
            return Resolve(_currentLocale, key);
        }
    }

    public string Get(string key, params object[] args) {
        var format = Get(key);
        return args.Length == 0 ? format : string.Format(format, args);
    }

    private string Resolve(string localeCode, string key) {
        if (_tables.TryGetValue(localeCode, out var table) && table.TryGet(key, out var value)) {
            return value;
        }

        if (!string.Equals(localeCode, LocaleCatalog.Fallback, StringComparison.OrdinalIgnoreCase)
            && _tables.TryGetValue(LocaleCatalog.Fallback, out var fallback)
            && fallback.TryGet(key, out var fallbackValue)) {
            return fallbackValue;
        }

        return key;
    }

    private static string? NormalizeLocale(string? localeCode) {
        if (string.IsNullOrWhiteSpace(localeCode)) {
            return null;
        }

        return LocaleCatalog.Find(localeCode.Trim())?.Code;
    }
}
