using System.Text.Json;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Input;

/// <summary>
///     Loads <c>config/platform/input_layout.json</c>. Writes GDD defaults if the file is missing.
/// </summary>
public static class InputLayoutStore {
    public const string RelativePath = "config/platform/input_layout.json";

    private static readonly JsonSerializerOptions WriteOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public static InputLayout LoadOrCreate(string? contentHintRoot = null, bool searchAncestors = true) {
        foreach (var path in CandidateFiles(contentHintRoot, searchAncestors)) {
            if (!File.Exists(path)) {
                continue;
            }

            var loaded = JsonSerializer.Deserialize<InputLayout>(File.ReadAllText(path), DataJson.Options);
            if (loaded is { Bindings.Count: > 0 }) {
                return loaded;
            }
        }

        var defaults = DefaultInputLayout.Create();
        var writePath = WriteTarget(contentHintRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(writePath)!);
        File.WriteAllText(writePath, JsonSerializer.Serialize(defaults, WriteOptions));
        return defaults;
    }

    public static string ToJson(InputLayout layout) {
        return JsonSerializer.Serialize(layout, WriteOptions);
    }

    private static string WriteTarget(string? hint) {
        if (!string.IsNullOrWhiteSpace(hint)) {
            return Path.Combine(hint, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "input_layout.json");
    }

    internal static IEnumerable<string> CandidateFiles(string? hint, bool searchAncestors = true) {
        var names = new[] { RelativePath.Replace('/', Path.DirectorySeparatorChar) };
        var roots = new List<string>();
        if (!string.IsNullOrWhiteSpace(hint)) {
            roots.Add(hint);
        }

        if (searchAncestors) {
            if (!string.IsNullOrWhiteSpace(AppContext.BaseDirectory)) {
                roots.Add(AppContext.BaseDirectory);
            }

            roots.Add(Directory.GetCurrentDirectory());
        }

        foreach (var root in roots) {
            if (!searchAncestors) {
                foreach (var name in names) {
                    yield return Path.Combine(root, name);
                }

                continue;
            }

            var dir = new DirectoryInfo(root);
            for (var i = 0; i < 10 && dir is not null; i++) {
                foreach (var name in names) {
                    yield return Path.Combine(dir.FullName, name);
                }

                dir = dir.Parent;
            }
        }
    }
}
