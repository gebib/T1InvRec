using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiTextFitTests {
    [Fact]
    public void Clip_UsesTwoDots_WhenTheNameDoesNotFit() {
        Assert.Equal("abc", UiTextFit.Clip("abc", 3, s => s.Length));
        Assert.Equal("ab..", UiTextFit.Clip("abcdef", 4, s => s.Length));
        Assert.Equal("..", UiTextFit.Clip("abcdef", 2, s => s.Length));
        Assert.DoesNotContain("...", UiTextFit.Clip("LongNicknameHere", 8, s => s.Length), StringComparison.Ordinal);
    }

    [Fact]
    public void Wrap_BreaksOnSpaces_AndSplitsOverlongTokens() {
        Assert.Equal(["hello", "world"], UiTextFit.Wrap("hello world", 5, s => s.Length));
        Assert.Equal(["abc", "def"], UiTextFit.Wrap("abcdef", 3, s => s.Length));
        var spans = UiTextFit.WrapSpans("aa bb", 2, s => s.Length);
        Assert.Equal([(0, 2), (3, 2)], spans);
        Assert.Equal(["a", "b"], UiTextFit.Wrap("a\nb", 10, s => s.Length));
        var emoji = char.ConvertFromUtf32(0x1F31F);
        Assert.Equal([emoji, emoji], UiTextFit.Wrap(emoji + emoji, 2, s => s.Length));
        Assert.Equal([emoji], UiTextFit.Wrap(emoji, 1, s => s.Length));
    }

    [Fact]
    public void Wrap_DoesNotMeasureEveryPrefix_OnLongPaste() {
        var measures = 0;
        var text = new string('a', 240);
        var lines = UiTextFit.Wrap(text, 10, s => {
            measures++;
            return s.Length;
        });
        Assert.Equal(24, lines.Count);
        Assert.True(measures < 1000, $"expected binary-search wrap, got {measures} measures");
    }
}
