using System.Text.Json;

namespace T1InvRec.Backend;

/// <summary>
///     Resolves config/platform/backend.json next to the exe or by walking up to the repo.
/// </summary>
public static class BackendConfigLoader {
    public const string DefaultBaseUrl = "http://127.0.0.1:5055";

    public static BackendSettings Load() {
        var env = Environment.GetEnvironmentVariable("T1INVREC_BACKEND_URL");
        if (!string.IsNullOrWhiteSpace(env)) {
            return new BackendSettings { BaseUrl = env.Trim().TrimEnd('/') };
        }

        foreach (var path in CandidateFiles()) {
            if (!File.Exists(path)) {
                continue;
            }

            try {
                var json = File.ReadAllText(path);
                var settings = JsonSerializer.Deserialize<BackendSettings>(json) ?? new BackendSettings();
                if (string.IsNullOrWhiteSpace(settings.BaseUrl)) {
                    settings.BaseUrl = DefaultBaseUrl;
                }

                settings.BaseUrl = settings.BaseUrl.Trim().TrimEnd('/');
                if (settings.TimeoutSeconds <= 0) {
                    settings.TimeoutSeconds = 3;
                }

                return settings;
            } catch (Exception) {
                /* try next candidate */
            }
        }

        return new BackendSettings();
    }

    private static IEnumerable<string> CandidateFiles() {
        var names = new[] {
            Path.Combine("config", "platform", "backend.json"),
            Path.Combine("config", "platform", "backend.json.example")
        };

        var roots = new List<string>();
        if (!string.IsNullOrWhiteSpace(AppContext.BaseDirectory)) {
            roots.Add(AppContext.BaseDirectory);
        }

        roots.Add(Environment.CurrentDirectory);

        foreach (var root in roots) {
            var dir = new DirectoryInfo(root);
            for (var i = 0; i < 8 && dir is not null; i++) {
                foreach (var name in names) {
                    yield return Path.Combine(dir.FullName, name);
                }

                dir = dir.Parent;
            }
        }
    }
}
