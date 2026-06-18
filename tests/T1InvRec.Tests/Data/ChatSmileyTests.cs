using T1InvRec.Data.Chat;

namespace T1InvRec.Tests.Data;

public sealed class ChatSmileyTests {
    public ChatSmileyTests() {
        ChatSmileyCatalog.Load(TestPaths.ContentRoot);
    }

    [Fact]
    public void Catalog_LoadsShippedSmileys() {
        var catalog = ChatSmileyCatalog.Current;
        Assert.True(catalog.Items.Count >= 40);
        Assert.Contains("faces", catalog.Categories);
        Assert.Contains(catalog.Items, item => item.Shortcut == ":)");
        Assert.Equal(":)", catalog.Items.First(item => item.Id == "smile").PickerShortcut);
        Assert.True(catalog.Items.First(item => item.Id == "heart_eyes").PickerShortcut.Length
                    <= catalog.Items.First(item => item.Id == "heart_eyes").Shortcut.Length);
        Assert.True(catalog.TryGetByGlyph("😊", out var smile));
        Assert.Equal("smile", smile.Id);
    }

    [Fact]
    public void TypedEmoticons_BecomeGlyphs() {
        var catalog = ChatSmileyCatalog.Current;
        Assert.Equal("😊", ChatSmileyShortcuts.Expand(":)", catalog));
        Assert.Equal("😞", ChatSmileyShortcuts.Expand(":(", catalog));
        Assert.Equal("😕", ChatSmileyShortcuts.Expand(":/", catalog));
        Assert.Equal("😃", ChatSmileyShortcuts.Expand(":D", catalog));
        Assert.Equal("😉", ChatSmileyShortcuts.Expand(";)", catalog));
        Assert.Equal("❤️", ChatSmileyShortcuts.Expand("<3", catalog));
        Assert.Equal("hi 😊", ChatSmileyShortcuts.Expand("hi :)", catalog));
        Assert.Equal(":smile:", ChatSmileyShortcuts.Expand(":smile:", catalog));
        Assert.Equal(":smile: 😊", ChatSmileyShortcuts.Expand(":smile: :)", catalog));
    }

    [Fact]
    public void NamedCodes_StayText_UntilTabAccepts() {
        var catalog = ChatSmileyCatalog.Current;
        Assert.True(ChatSmileyShortcuts.IsNamedCode(":smile:"));
        Assert.False(ChatSmileyShortcuts.IsNamedCode(":v:"));
        Assert.False(ChatSmileyShortcuts.IsNamedCode(":)"));
        Assert.Equal(":smile:", ChatSmileyShortcuts.Expand(":smile:", catalog));

        Assert.True(ChatSmileyShortcuts.TrySuggest(":smi", 4, out var hit, catalog));
        Assert.Equal(":smile:", hit.Shortcut);
        Assert.Equal("le:", hit.Suffix);
        Assert.Equal("😊", hit.Glyph);

        Assert.True(ChatSmileyShortcuts.TryAccept("say :smi", "say :smi".Length, out var next, out var caret, catalog));
        Assert.Equal("say 😊", next);
        Assert.Equal("say 😊".Length, caret);

        Assert.True(ChatSmileyShortcuts.TryAccept(":smile:", 7, out var full, out _, catalog));
        Assert.Equal("😊", full);
        Assert.False(ChatSmileyShortcuts.TrySuggest("hello", 5, out _, catalog));
        Assert.False(ChatSmileyShortcuts.TrySuggest(":", 1, out _, catalog));
    }

    [Fact]
    public void UrlSlash_IsNotAMehFace() {
        var catalog = ChatSmileyCatalog.Current;
        Assert.Equal("http://x", ChatSmileyShortcuts.Expand("http://x", catalog));
        Assert.Equal("see 😕", ChatSmileyShortcuts.Expand("see :/", catalog));
    }

    [Fact]
    public void Caret_StaysAfterTheInsertedGlyph() {
        var catalog = ChatSmileyCatalog.Current;
        var (_, caret) = ChatSmileyShortcuts.Apply("hello :)", "hello :)".Length, catalog);
        Assert.Equal("hello 😊".Length, caret);
    }

    [Fact]
    public void AtlasJson_ListsEveryCatalogId() {
        var atlasPath = Path.Combine(TestPaths.ContentRoot, "UI", "ChatSmileys", "atlas.json");
        Assert.True(File.Exists(atlasPath), "run tools_and_docs/tmp/pack_chat_smileys.py");
        var json = File.ReadAllText(atlasPath);
        foreach (var item in ChatSmileyCatalog.Current.Items) {
            Assert.Contains("\"" + item.Id + "\"", json, StringComparison.Ordinal);
        }
    }
}
