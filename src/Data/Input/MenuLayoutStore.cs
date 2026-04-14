using System.Text.Json;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Input;

/// <summary>
///     Loads <c>config/platform/menu_layout.json</c>. Writes defaults if the file is missing.
/// </summary>
public static class MenuLayoutStore {
    public const string RelativePath = "config/platform/menu_layout.json";

    private static readonly JsonSerializerOptions WriteOptions = new() {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public static MenuKeyLayout LoadOrCreate(string? contentHintRoot = null, bool searchAncestors = true) {
        foreach (var path in CandidateFiles(contentHintRoot, searchAncestors)) {
            if (!File.Exists(path)) {
                continue;
            }

            var loaded = JsonSerializer.Deserialize<MenuKeyLayout>(File.ReadAllText(path), DataJson.Options);
            if (loaded is { Bindings.Count: > 0 }) {
                MergeDefaults(loaded);
                MigrateReopenTab(loaded);
                return loaded;
            }
        }

        var defaults = DefaultMenuLayout.Create();
        var writePath = WriteTarget(contentHintRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(writePath)!);
        File.WriteAllText(writePath, JsonSerializer.Serialize(defaults, WriteOptions));
        return defaults;
    }

    public static void Save(MenuKeyLayout layout, string? contentHintRoot = null) {
        var writePath = WriteTarget(contentHintRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(writePath)!);
        File.WriteAllText(writePath, ToJson(layout));
    }

    public static string ToJson(MenuKeyLayout layout) {
        return JsonSerializer.Serialize(layout, WriteOptions);
    }

    public static void MigrateReopenTab(MenuKeyLayout layout) {
        foreach (var binding in layout.Bindings) {
            if (binding.Action != MenuAction.ReopenTab) {
                continue;
            }

            if (string.Equals(binding.Key, "O", StringComparison.OrdinalIgnoreCase) && binding.Ctrl && binding.Shift && !binding.Alt) {
                binding.Key = "T";
            }
        }
    }

    public static void EnsureSpaceConfirm(MenuKeyLayout layout) {
        foreach (var binding in layout.Bindings) {
            if (binding.Action == MenuAction.Confirm
                && string.Equals(binding.Key, "Space", StringComparison.OrdinalIgnoreCase)
                && !binding.Ctrl
                && !binding.Shift
                && !binding.Alt) {
                return;
            }
        }

        layout.Bindings.Add(new MenuBinding { Action = MenuAction.Confirm, Key = "Space" });
    }

    public static void MergeDefaults(MenuKeyLayout layout) {
        var have = layout.Bindings.Select(b => b.Action).ToHashSet();
        foreach (var binding in DefaultMenuLayout.Create().Bindings) {
            if (have.Add(binding.Action)) {
                layout.Bindings.Add(binding);
            }
        }

        EnsureSpaceConfirm(layout);
        EnsureEditCellInsert(layout);
    }

    public static void EnsureEditCellInsert(MenuKeyLayout layout) {
        foreach (var binding in layout.Bindings) {
            if (binding.Action == MenuAction.EditCell
                && string.Equals(binding.Key, "Insert", StringComparison.OrdinalIgnoreCase)
                && !binding.Ctrl
                && !binding.Shift
                && !binding.Alt) {
                return;
            }
        }

        layout.Bindings.Add(new MenuBinding { Action = MenuAction.EditCell, Key = "Insert" });
    }

    private static string WriteTarget(string? hint) {
        if (!string.IsNullOrWhiteSpace(hint)) {
            return Path.Combine(hint, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        }

        return Path.Combine(AppContext.BaseDirectory, "config", "platform", "menu_layout.json");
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
