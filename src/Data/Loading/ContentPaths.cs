namespace T1InvRec.Data.Loading;

/// <summary>
///     Resolves the shipped content root <c>content/T1InvRec</c> next to the exe or by walking up to the repo.
/// </summary>
public static class ContentPaths {
    public const string RelativeRoot = "content/T1InvRec";

    public static string ResolveContentRoot() {
        foreach (var candidate in Candidates()) {
            if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "README.md"))) {
                return Path.GetFullPath(candidate);
            }

            if (Directory.Exists(Path.Combine(candidate, "Data")) || Directory.Exists(Path.Combine(candidate, "Localization"))) {
                return Path.GetFullPath(candidate);
            }
        }

        throw new DirectoryNotFoundException("Could not locate content/T1InvRec.");
    }

    public static string DataDirectory(string contentRoot) {
        return Path.Combine(contentRoot, "Data");
    }

    public static string MapsDirectory(string contentRoot) {
        return Path.Combine(contentRoot, "Maps");
    }

    private static IEnumerable<string> Candidates() {
        yield return Path.Combine(AppContext.BaseDirectory, "content", "T1InvRec");
        yield return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, RelativeRoot));

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 10 && dir is not null; i++) {
            yield return Path.Combine(dir.FullName, "content", "T1InvRec");
            dir = dir.Parent;
        }

        dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var i = 0; i < 8 && dir is not null; i++) {
            yield return Path.Combine(dir.FullName, "content", "T1InvRec");
            dir = dir.Parent;
        }
    }
}
