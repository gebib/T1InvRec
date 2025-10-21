namespace T1InvRec.Data.Localization;

/// <summary>
///     Resolves player-facing localized strings with fallback to English.
/// </summary>
public interface ILocalizationService {
    string CurrentLocale { get; }

    IReadOnlyList<LocaleInfo> SupportedLocales { get; }

    event Action<string>? LocaleChanged;

    bool TrySetLocale(string localeCode);

    string Get(string key);

    string Get(string key, params object[] args);
}
