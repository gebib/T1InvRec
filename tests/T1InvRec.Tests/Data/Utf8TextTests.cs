using T1InvRec.Data.Text;

namespace T1InvRec.Tests.Data;

public sealed class Utf8TextTests {
    [Fact]
    public void ClipGraphemes_KeepsFourByteEmojiWhole() {
        var star = char.ConvertFromUtf32(0x1F31F);
        Assert.Equal(2, star.Length);
        Assert.Equal(1, Utf8Text.GraphemeCount(star));
        Assert.Equal(star, Utf8Text.ClipGraphemes(star + "x", 1));
        Assert.Equal(4, Utf8Text.Utf8ByteCount(star));
    }

    [Fact]
    public void ClipUtf8Bytes_DoesNotSplitACodePoint() {
        var star = char.ConvertFromUtf32(0x1F31F);
        Assert.Equal("", Utf8Text.ClipUtf8Bytes(star, 3));
        Assert.Equal(star, Utf8Text.ClipUtf8Bytes(star, 4));
        var chat = Utf8Text.ClipChat(star + new string('a', 800));
        Assert.StartsWith(star, chat);
        Assert.Equal(Utf8Text.ChatMaxGraphemes, Utf8Text.GraphemeCount(chat));
        Assert.True(Utf8Text.Utf8ByteCount(chat) <= Utf8Text.ChatMaxUtf8Bytes);
    }

    [Fact]
    public void Sanitize_ReplacesLoneSurrogates_KeepsPendingHighWhenAsked() {
        Assert.Equal("\uFFFD", Utf8Text.Sanitize("\uD83C"));
        Assert.Equal("\uD83C", Utf8Text.Sanitize("\uD83C", keepPendingHighSurrogate: true));
        var star = char.ConvertFromUtf32(0x1F31F);
        Assert.Equal(star, Utf8Text.Sanitize(star));
    }

    [Fact]
    public void Advance_WalksGraphemeClusters() {
        var star = char.ConvertFromUtf32(0x1F31F);
        var text = "a" + star + "b";
        Assert.Equal(1, Utf8Text.Advance(text, 0));
        Assert.Equal(3, Utf8Text.Advance(text, 1));
        Assert.Equal(1, Utf8Text.Retreat(text, 3));
        Assert.Equal(1, Utf8Text.AlignDown(text, 2));
        Assert.Equal(3, Utf8Text.AlignEnd(text, 2));
        Assert.Equal(3, Utf8Text.AlignEnd(text, 3));
    }
}
