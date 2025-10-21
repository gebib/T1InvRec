namespace T1InvRec.Data.Localization;

/// <summary>
///     BCP 47 locale codes and metadata for all player-selectable languages.
/// </summary>
public static class LocaleCatalog {
    public const string English = "en";
    public const string ChineseSimplified = "zh-Hans";
    public const string Russian = "ru";
    public const string German = "de";
    public const string Portuguese = "pt-BR";
    public const string Spanish = "es";
    public const string French = "fr";

    public const string Default = English;
    public const string Fallback = English;

    public static IReadOnlyList<LocaleInfo> All { get; } = [
        new() { Code = English, EnglishName = "English", NativeName = "English", ButtonLabel = "English", FlagEmoji = "🇺🇸" },
        new() { Code = ChineseSimplified, EnglishName = "Chinese (Simplified)", NativeName = "简体中文", ButtonLabel = "Chinese", FlagEmoji = "🇨🇳" },
        new() { Code = Russian, EnglishName = "Russian", NativeName = "Русский", ButtonLabel = "Russian", FlagEmoji = "🇷🇺" },
        new() { Code = German, EnglishName = "German", NativeName = "Deutsch", ButtonLabel = "Deutsch", FlagEmoji = "🇩🇪" },
        new() { Code = Portuguese, EnglishName = "Portuguese (Brazil)", NativeName = "Português", ButtonLabel = "Portugues", FlagEmoji = "🇧🇷" },
        new() { Code = Spanish, EnglishName = "Spanish", NativeName = "Español", ButtonLabel = "Espanol", FlagEmoji = "🇪🇸" },
        new() { Code = French, EnglishName = "French", NativeName = "Français", ButtonLabel = "Francais", FlagEmoji = "🇫🇷" }
    ];

    public static bool IsSupported(string localeCode) {
        return All.Any(l => string.Equals(l.Code, localeCode, StringComparison.OrdinalIgnoreCase));
    }

    public static LocaleInfo? Find(string localeCode) {
        return All.FirstOrDefault(l => string.Equals(l.Code, localeCode, StringComparison.OrdinalIgnoreCase));
    }
}
