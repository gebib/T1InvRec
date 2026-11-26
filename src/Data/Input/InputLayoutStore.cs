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
                EnsureToggleTerminal(loaded);
                EnsurePauseOrBackText(loaded);
                EnsureMouseBrowseButtons(loaded);
                EnsureBookmarkRecall(loaded);
                EnsureMarqueeBinds(loaded);
                ChatBinds.EnsureConventions(loaded);
                return loaded;
            }
        }

        var defaults = DefaultInputLayout.Create();
        EnsureToggleTerminal(defaults);
        EnsurePauseOrBackText(defaults);
        EnsureMouseBrowseButtons(defaults);
        EnsureBookmarkRecall(defaults);
        EnsureMarqueeBinds(defaults);
        ChatBinds.EnsureConventions(defaults);
        var writePath = WriteTarget(contentHintRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(writePath)!);
        File.WriteAllText(writePath, JsonSerializer.Serialize(defaults, WriteOptions));
        return defaults;
    }

    public static void Save(InputLayout layout, string? contentHintRoot = null) {
        var writePath = WriteTarget(contentHintRoot);
        Directory.CreateDirectory(Path.GetDirectoryName(writePath)!);
        File.WriteAllText(writePath, ToJson(layout));
    }

    /// <summary>
    ///     Console key (` / ~), Ctrl+`, and Ctrl+Alt+T. Ctrl+Shift+T stays a Chrome-style reopen-tab chord.
    /// </summary>
    public static void EnsureToggleTerminal(InputLayout layout) {
        layout.Bindings.RemoveAll(binding =>
            binding.Action == InputAction.ToggleTerminal
            && string.Equals(binding.Key, "T", StringComparison.OrdinalIgnoreCase)
            && binding.Ctrl
            && !binding.Alt);

        EnsureChord(layout, "OemTilde", ctrl: false, shift: false, alt: false);
        EnsureChord(layout, "OemTilde", ctrl: false, shift: true, alt: false);
        EnsureChord(layout, "OemTilde", ctrl: true, shift: false, alt: false);
        EnsureChord(layout, "T", ctrl: true, shift: false, alt: true);
        foreach (var binding in layout.Bindings) {
            if (binding.Action == InputAction.ToggleTerminal) {
                binding.Contexts = [InputContext.Always];
            }
        }
    }

    public static void EnsurePauseOrBackText(InputLayout layout) {
        foreach (var binding in layout.Bindings) {
            if (binding.Action != InputAction.PauseOrBack) {
                continue;
            }

            if (!binding.Contexts.Contains(InputContext.Text)) {
                binding.Contexts.Add(InputContext.Text);
            }
        }
    }

    /// <summary>
    ///     Browser-style mouse back/forward (XButton1 / XButton2). Frozen menu-nav, never gameplay.
    /// </summary>
    public static void EnsureMouseBrowseButtons(InputLayout layout) {
        EnsureMouseAction(
            layout,
            InputAction.PauseOrBack,
            "XButton1",
            [InputContext.Menu, InputContext.Pause, InputContext.Terminal, InputContext.Text]);
        EnsureMouseAction(
            layout,
            InputAction.MenuForward,
            "XButton2",
            [InputContext.Menu, InputContext.Pause]);
    }

    private static void EnsureMouseAction(InputLayout layout, InputAction action, string mouse, InputContext[] contexts) {
        var existing = layout.Bindings.FirstOrDefault(binding =>
            binding.Action == action
            && string.Equals(binding.Mouse, mouse, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrEmpty(binding.Key));
        if (existing is null) {
            layout.Bindings.Add(new InputBinding {
                Action = action,
                Mouse = mouse,
                Contexts = [..contexts]
            });
            return;
        }

        foreach (var context in contexts) {
            if (!existing.Contexts.Contains(context)) {
                existing.Contexts.Add(context);
            }
        }

        existing.Contexts.RemoveAll(context => context == InputContext.Gameplay);
    }

    /// <summary>
    ///     LMB-drag boxes; MMB-drag lassos. Layouts that still have the previous
    ///     default pair (lasso on Left, box on Middle) are swapped back.
    /// </summary>
    public static void EnsureMarqueeBinds(InputLayout layout) {
        var leftHoldLasso = PlainMouseHold(layout, InputAction.LassoSelect, "Left");
        var middleHoldBox = PlainMouseHold(layout, InputAction.BoxSelect, "Middle");
        var leftHoldBox = PlainMouseHold(layout, InputAction.BoxSelect, "Left");
        var middleHoldLasso = PlainMouseHold(layout, InputAction.LassoSelect, "Middle");
        if (leftHoldLasso is not null && middleHoldBox is not null && leftHoldBox is null && middleHoldLasso is null) {
            leftHoldLasso.Mouse = "Middle";
            middleHoldBox.Mouse = "Left";
        }

        if (!layout.Bindings.Any(b => b.Action == InputAction.LassoSelect && !InputChord.IsEmpty(b))) {
            layout.Bindings.Add(new InputBinding {
                Action = InputAction.LassoSelect,
                Mouse = "Middle",
                Hold = true,
                Contexts = [InputContext.Gameplay]
            });
        }

        if (!layout.Bindings.Any(b => b.Action == InputAction.BoxSelect && !InputChord.IsEmpty(b))) {
            layout.Bindings.Add(new InputBinding {
                Action = InputAction.BoxSelect,
                Mouse = "Left",
                Hold = true,
                Contexts = [InputContext.Gameplay]
            });
        }
    }

    private static InputBinding? PlainMouseHold(InputLayout layout, InputAction action, string mouse) {
        return layout.Bindings.FirstOrDefault(b =>
            b.Action == action
            && string.Equals(b.Mouse, mouse, StringComparison.OrdinalIgnoreCase)
            && b.Hold
            && !b.Ctrl
            && !b.Shift
            && !b.Alt
            && string.IsNullOrEmpty(b.Key));
    }

    /// <summary>F1–F12 jump to a Ctrl+F bookmark. GDD only names the set chord.</summary>
    public static void EnsureBookmarkRecall(InputLayout layout) {
        for (var i = 1; i <= 12; i++) {
            var slot = i;
            if (layout.Bindings.Any(b =>
                    b.Action == InputAction.CameraBookmark
                    && string.Equals(b.Key, "F" + slot, StringComparison.OrdinalIgnoreCase)
                    && !b.Ctrl)) {
                continue;
            }

            layout.Bindings.Add(new InputBinding {
                Action = InputAction.CameraBookmark,
                Key = "F" + slot,
                Slot = slot,
                Contexts = [InputContext.Gameplay]
            });
        }
    }

    private static void EnsureChord(InputLayout layout, string key, bool ctrl, bool shift, bool alt) {
        if (layout.Bindings.Any(binding =>
                binding.Action == InputAction.ToggleTerminal
                && string.Equals(binding.Key, key, StringComparison.OrdinalIgnoreCase)
                && binding.Ctrl == ctrl
                && binding.Shift == shift
                && binding.Alt == alt)) {
            return;
        }

        layout.Bindings.Add(new InputBinding {
            Action = InputAction.ToggleTerminal,
            Key = key,
            Ctrl = ctrl,
            Shift = shift,
            Alt = alt,
            Contexts = [InputContext.Always]
        });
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
