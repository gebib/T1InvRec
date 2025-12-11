using T1InvRec.Data.Layout;

namespace T1InvRec.Tests.Layout;

public sealed class LetterboxMathTests {
    [Fact]
    public void Fit_1080p_IsIdentity() {
        var fit = LetterboxMath.Fit(1920, 1080);
        Assert.Equal(1f, fit.Scale);
        Assert.Equal(0, fit.OffsetX);
        Assert.Equal(0, fit.OffsetY);
        Assert.Equal((100, 200), fit.ScreenToDesign(100, 200));
        Assert.Equal((100, 200), fit.DesignToScreen(100, 200));
    }

    [Fact]
    public void Fit_1440p_CentersUnscaledFrame() {
        var fit = LetterboxMath.Fit(2560, 1440);
        Assert.Equal(1f, fit.Scale);
        Assert.Equal(320, fit.OffsetX);
        Assert.Equal(180, fit.OffsetY);
        Assert.Equal((0, 0), fit.ScreenToDesign(320, 180));
        Assert.Equal((1920, 1080), fit.ScreenToDesign(2240, 1260));
        Assert.Equal((1280, 720), fit.DesignToScreen(960, 540));
    }

    [Fact]
    public void Fit_16By10_LetterboxesVertically() {
        var fit = LetterboxMath.Fit(1920, 1200);
        Assert.Equal(1f, fit.Scale);
        Assert.Equal(0, fit.OffsetX);
        Assert.Equal(60, fit.OffsetY);
        Assert.Equal((960, 540), fit.ScreenToDesign(960, 600));
    }

    [Fact]
    public void Fit_Ultrawide_PillarsUnscaledFrame() {
        var fit = LetterboxMath.Fit(2560, 1080);
        Assert.Equal(1f, fit.Scale);
        Assert.Equal(320, fit.OffsetX);
        Assert.Equal(0, fit.OffsetY);
    }

    [Fact]
    public void Fit_BelowMinimum_ScalesDownAsFallback() {
        var fit = LetterboxMath.Fit(1280, 720);
        Assert.Equal(2f / 3f, fit.Scale, 5);
        var (sx, sy) = fit.DesignToScreen(1920, 1080);
        Assert.InRange(sx, 1279, 1281);
        Assert.InRange(sy, 719, 721);
    }
}
