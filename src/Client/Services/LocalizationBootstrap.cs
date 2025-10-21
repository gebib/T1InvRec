using T1InvRec.Data.Localization;

namespace T1InvRec.Client.Services;

/// <summary>
///     Loads localization tables at startup and exposes the shared <see cref="ILocalizationService" />.
/// </summary>
public static class LocalizationBootstrap {
    public static ILocalizationService Service { get; private set; } = null!;

    /// <summary>
    ///     Initializes localization from <paramref name="localizationRoot" /> (relative to output dir or cwd).
    /// </summary>
    public static void Initialize(string localizationRoot, string? initialLocale = null) {
        var resolvedRoot = ResolveContentPath(localizationRoot);
        var loader = new LocalizationLoader();
        var tables = loader.LoadAll(resolvedRoot);
        Service = new LocalizationService(tables, initialLocale ?? LocaleCatalog.Default);
    }

    private static string ResolveContentPath(string relativeOrAbsolutePath) {
        if (Path.IsPathRooted(relativeOrAbsolutePath)) {
            return relativeOrAbsolutePath;
        }

        var fromOutput = Path.Combine(AppContext.BaseDirectory, relativeOrAbsolutePath);
        if (Directory.Exists(fromOutput)) {
            return fromOutput;
        }

        return Path.GetFullPath(relativeOrAbsolutePath);
    }
}
