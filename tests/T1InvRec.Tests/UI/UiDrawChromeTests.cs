using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class UiDrawChromeTests {
    [Fact]
    public void SelectionAndWash_ComeFromThemeTokens() {
        Assert.Equal(UiTheme.TextSelect, UiTheme.OrangeGlow);
        Assert.True(UiTheme.TextSelect.G > UiTheme.TextSelect.R, "selection is olive, not orange");
        Assert.True(UiTheme.TextSelect.G > UiTheme.TextSelect.B);
        Assert.InRange(UiTheme.TextSelect.A, 80, 150);
        Assert.Equal(0, UiTheme.TextSelectEdge.A);
        Assert.Equal(UiTheme.Ink, UiTheme.TextSelectInk);
        Assert.Equal(UiTheme.CyanSoft, UiTheme.Caret);
        Assert.Equal(36, UiTheme.FocusWash.A);
        Assert.Equal(UiTheme.Orange.R, UiTheme.FocusWash.R);
        Assert.Equal(UiTheme.Cyan.R, UiTheme.HoverWash.R);
        Assert.Equal(36, UiTheme.HoverWash.A);
        Assert.Equal(31, UiTheme.TextFieldHeight);
    }

    [Fact]
    public void GlyphSpan_StaysAtLeastTwoPixels() {
        var span = UiDraw.GlyphSpan(10, 10, 4, 12);
        Assert.Equal(2, span.Width);
        Assert.Equal(12, span.Height);
        Assert.Equal(10, span.X);
        Assert.Equal(4, span.Y);
    }

    [Fact]
    public void HighlightBand_PadsInkEvenly() {
        UiDraw.HighlightBand(0, 18, 4, 16, out var y, out var height);
        Assert.Equal(18, height);
        Assert.Equal(4 - y, (y + height) - 16, 3);
    }

    [Fact]
    public void TextSelectSpan_CentersOnLowSittingInk() {
        var span = UiDraw.TextSelectSpan(10, 40, 0, 18, 5, 17);
        Assert.Equal(5 - span.Y, span.Bottom - 17);
        Assert.Equal(18, span.Height);
    }

    [Fact]
    public void AlignInk_DropsDrawOriginWhenInkSitsHighInTheLineBox() {
        const float boundsHeight = 56f;
        const float lineBox = 24f * 23f / 14f;
        const float inkTop = 3f;
        const float inkBottom = 21f;
        var lineBoxY = (boundsHeight - lineBox) * 0.5f;
        var inkY = UiDraw.AlignInk(0f, boundsHeight, inkTop, inkBottom);
        Assert.True(inkY > lineBoxY, $"ink {inkY} should sit below line-box {lineBoxY}");
    }

    [Fact]
    public void CodeFont_SelectionBand_PadsCapsAndDescendersEvenly() {
        using var font = CodeFont.Load();
        UiDraw.HighlightBand(0, CodeFont.LineHeight, font.InkTop, font.InkBottom, out var y, out var height);
        var padTop = font.InkTop - y;
        var padBottom = (y + height) - font.InkBottom;
        Assert.Equal(padTop, padBottom, 1);
    }
}
