using System.Text.Json.Serialization;
using T1InvRec.Data.Loading;

namespace T1InvRec.Data.Chat;

public sealed class ChatSmileyFile {
    public string Attribution { get; set; } = "";
    public List<string> Categories { get; set; } = [];
    public List<ChatSmileyItem> Items { get; set; } = [];
}

public sealed class ChatSmileyItem {
    public string Id { get; set; } = "";
    public string Glyph { get; set; } = "";
    public string Category { get; set; } = "";
    public string Twemoji { get; set; } = "";
    public List<string> Shortcuts { get; set; } = [];

    [JsonIgnore]
    public string Shortcut => Shortcuts.Count > 0 ? Shortcuts[0] : "";

    /// <summary>Shortest typed token, used under picker icons so labels stay inside the cell.</summary>
    [JsonIgnore]
    public string PickerShortcut {
        get {
            string? best = null;
            foreach (var item in Shortcuts) {
                if (string.IsNullOrEmpty(item)) {
                    continue;
                }

                if (best is null || item.Length < best.Length) {
                    best = item;
                }
            }

            return best ?? "";
        }
    }
}

/// <summary>Shipped chat smiley list. Picker, shortcuts, and atlas frames share these ids.</summary>
public sealed class ChatSmileyCatalog {
    public const string RelativePath = "UI/ChatSmileys/catalog.json";

    public static ChatSmileyCatalog Empty { get; } = new() { File = new ChatSmileyFile() };

    public static ChatSmileyCatalog Current { get; private set; } = Empty;

    public ChatSmileyFile File { get; init; } = new();

    public IReadOnlyList<ChatSmileyItem> Items => File.Items;

    public IReadOnlyList<string> Categories =>
        File.Categories.Count > 0
            ? File.Categories
            : File.Items.Select(item => item.Category).Distinct(StringComparer.Ordinal).ToArray();

    public static ChatSmileyCatalog Load(string? contentRoot = null) {
        var root = string.IsNullOrWhiteSpace(contentRoot)
            ? ContentPaths.ResolveContentRoot()
            : Path.GetFullPath(contentRoot);
        var path = Path.Combine(root, RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!System.IO.File.Exists(path)) {
            Current = Empty;
            return Current;
        }

        var file = DataJson.Required<ChatSmileyFile>(path);
        file.Items = file.Items
            .Where(item => !string.IsNullOrEmpty(item.Id) && !string.IsNullOrEmpty(item.Glyph))
            .ToList();
        Current = new ChatSmileyCatalog { File = file };
        return Current;
    }

    public IReadOnlyList<ChatSmileyItem> InCategory(string category) {
        return File.Items
            .Where(item => item.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public bool TryGetByGlyph(string glyph, out ChatSmileyItem item) {
        foreach (var candidate in File.Items) {
            if (candidate.Glyph.Equals(glyph, StringComparison.Ordinal)) {
                item = candidate;
                return true;
            }
        }

        item = null!;
        return false;
    }
}
