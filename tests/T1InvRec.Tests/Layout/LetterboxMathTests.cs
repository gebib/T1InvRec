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
        Assert.Equal((-320, -180, 2560, 1440), fit.DesignWorkArea());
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
        Assert.Equal((-320, 0, 2560, 1080), fit.DesignWorkArea());
    }

    [Fact]
    public void Fit_BelowMinimum_ScalesDownAsFallback() {
        var fit = LetterboxMath.Fit(1280, 720);
        Assert.Equal(2f / 3f, fit.Scale, 5);
        var (sx, sy) = fit.DesignToScreen(1920, 1080);
        Assert.InRange(sx, 1279, 1281);
        Assert.InRange(sy, 719, 721);
    }

    [Fact]
    public void NativeCentered_DoesNotScale() {
        var dest = LetterboxMath.NativeCentered(1920, 1080, 1692, 929);
        Assert.Equal(1692, dest.Width);
        Assert.Equal(929, dest.Height);
        Assert.Equal((1920 - 1692) / 2, dest.X);
        Assert.Equal((1080 - 929) / 2, dest.Y);
    }

    [Fact]
    public void NativeStill_1692x929_StaysInside1080pMenuPlate() {
        var plate = LetterboxMath.Fit(1920, 1080);
        var still = LetterboxMath.NativeCentered(1920, 1080, 1692, 929);
        Assert.True(still.X >= plate.OffsetX);
        Assert.True(still.Y >= plate.OffsetY);
        Assert.True(still.X + still.Width <= plate.OffsetX + LetterboxMath.DesignWidth);
        Assert.True(still.Y + still.Height <= plate.OffsetY + LetterboxMath.DesignHeight);
    }

    [Fact]
    public void NativeStill_4000x2194_PeeksAround1080pPlateOn1440pWindow() {
        var plate = LetterboxMath.Fit(2560, 1440);
        var still = LetterboxMath.NativeCentered(2560, 1440, 4000, 2194);
        Assert.True(still.X < plate.OffsetX);
        Assert.True(still.Y < plate.OffsetY);
        Assert.True(still.X + still.Width > plate.OffsetX + LetterboxMath.DesignWidth);
        Assert.True(still.Y + still.Height > plate.OffsetY + LetterboxMath.DesignHeight);
    }
}
