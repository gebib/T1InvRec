using T1InvRec.Data.Debug;
using T1InvRec.Data.Layout;

namespace T1InvRec.Tests.Debug;

public sealed class DebugWindowSizeTests {
    [Theory]
    [InlineData("hd", 1920, 1080)]
    [InlineData("1080p", 1920, 1080)]
    [InlineData("2k", 2560, 1440)]
    [InlineData("qhd", 2560, 1440)]
    [InlineData("4k", 3840, 2160)]
    [InlineData("1920x1080", 1920, 1080)]
    [InlineData("2560×1440", 2560, 1440)]
    [InlineData("2048x2048", 2048, 2048)]
    public void TryParseToken_AcceptsPresetsAndWxH(string token, int width, int height) {
        Assert.True(DebugWindowSize.TryParseToken(token, out var w, out var h));
        Assert.Equal(width, w);
        Assert.Equal(height, h);
    }

    [Theory]
    [InlineData("800x600")]
    [InlineData("hd1080")]
    [InlineData("maybe")]
    public void TryParseToken_RejectsUndersizeAndJunk(string token) {
        Assert.False(DebugWindowSize.TryParseToken(token, out _, out _));
    }

    [Fact]
    public void TryParse_TwoIntegers() {
        Assert.True(DebugWindowSize.TryParse(["2560", "1440"], out var w, out var h));
        Assert.Equal(2560, w);
        Assert.Equal(1440, h);
    }

    [Fact]
    public void Label_NamesPresets() {
        Assert.Equal("1920x1080 (hd)", DebugWindowSize.Label(LetterboxMath.DesignWidth, LetterboxMath.DesignHeight));
        Assert.Equal("2560x1440 (2k)", DebugWindowSize.Label(2560, 1440));
        Assert.Equal("2048x2048", DebugWindowSize.Label(2048, 2048));
    }

    [Fact]
    public void Centered_PutsWindowOnDesktop() {
        var box = DebugWindowSize.Centered(1920, 1080, 2560, 1440);
        Assert.Equal(320, box.X);
        Assert.Equal(180, box.Y);
        Assert.Equal(1920, box.Width);
        Assert.Equal(1080, box.Height);
    }
}
