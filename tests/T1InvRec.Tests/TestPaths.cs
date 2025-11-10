namespace T1InvRec.Tests;

/// <summary>
///     Repo content root so tests load the same pack as the game.
/// </summary>
public static class TestPaths {
    public static string ContentRoot { get; } = Resolve();

    private static string Resolve() {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 12 && dir is not null; i++) {
            var candidate = Path.Combine(dir.FullName, "content", "T1InvRec");
            if (Directory.Exists(Path.Combine(candidate, "Data"))) {
                return Path.GetFullPath(candidate);
            }

            dir = dir.Parent;
        }

        var cwd = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "content", "T1InvRec"));
        if (Directory.Exists(Path.Combine(cwd, "Data"))) {
            return cwd;
        }

        throw new DirectoryNotFoundException("Could not locate content/T1InvRec for tests.");
    }
}
