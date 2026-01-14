namespace T1InvRec.Data.Localization;

/// <summary>
///     BCP 47 locale codes and metadata for all player-selectable languages.
/// </summary>
public static class LocaleCatalog {
    public const string English = "en";
    public const string ChineseSimplified = "zh-Hans";
    public const string Russian = "ru";
    public const string German = "de";
    public const string Spanish = "es";
    public const string Portuguese = "pt-BR";
    public const string French = "fr";
    public const string Japanese = "ja";
    public const string Korean = "ko";
    public const string Polish = "pl";
    public const string Italian = "it";
    public const string Turkish = "tr";
    public const string Czech = "cs";
    public const string Ukrainian = "uk";

    public const string Default = English;
    public const string Fallback = English;

    public static IReadOnlyList<LocaleInfo> All { get; } = [
        new() { Code = English, EnglishName = "English", NativeName = "English", ButtonLabel = "English", FlagEmoji = "🇺🇸" },
        new() { Code = ChineseSimplified, EnglishName = "Chinese (Simplified)", NativeName = "简体中文", ButtonLabel = "Chinese", FlagEmoji = "🇨🇳" },
        new() { Code = Russian, EnglishName = "Russian", NativeName = "Русский", ButtonLabel = "Russian", FlagEmoji = "🇷🇺" },
        new() { Code = German, EnglishName = "German", NativeName = "Deutsch", ButtonLabel = "Deutsch", FlagEmoji = "🇩🇪" },
        new() { Code = Spanish, EnglishName = "Spanish", NativeName = "Español", ButtonLabel = "Espanol", FlagEmoji = "🇪🇸" },
        new() { Code = Portuguese, EnglishName = "Portuguese (Brazil)", NativeName = "Português", ButtonLabel = "Portugues", FlagEmoji = "🇧🇷" },
        new() { Code = French, EnglishName = "French", NativeName = "Français", ButtonLabel = "Francais", FlagEmoji = "🇫🇷" },
        new() { Code = Japanese, EnglishName = "Japanese", NativeName = "日本語", ButtonLabel = "Japanese", FlagEmoji = "🇯🇵" },
        new() { Code = Korean, EnglishName = "Korean", NativeName = "한국어", ButtonLabel = "Korean", FlagEmoji = "🇰🇷" },
        new() { Code = Polish, EnglishName = "Polish", NativeName = "Polski", ButtonLabel = "Polski", FlagEmoji = "🇵🇱" },
        new() { Code = Italian, EnglishName = "Italian", NativeName = "Italiano", ButtonLabel = "Italiano", FlagEmoji = "🇮🇹" },
        new() { Code = Turkish, EnglishName = "Turkish", NativeName = "Türkçe", ButtonLabel = "Turkce", FlagEmoji = "🇹🇷" },
        new() { Code = Czech, EnglishName = "Czech", NativeName = "Čeština", ButtonLabel = "Cestina", FlagEmoji = "🇨🇿" },
        new() { Code = Ukrainian, EnglishName = "Ukrainian", NativeName = "Українська", ButtonLabel = "Ukrainian", FlagEmoji = "🇺🇦" }
    ];

    public static bool IsSupported(string localeCode) {
        return All.Any(l => string.Equals(l.Code, localeCode, StringComparison.OrdinalIgnoreCase));
    }

    public static LocaleInfo? Find(string localeCode) {
        return All.FirstOrDefault(l => string.Equals(l.Code, localeCode, StringComparison.OrdinalIgnoreCase));
    }
}
