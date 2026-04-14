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
}
