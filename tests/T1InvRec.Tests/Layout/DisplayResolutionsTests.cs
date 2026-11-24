using T1InvRec.Data.Layout;

namespace T1InvRec.Tests.Layout;

public sealed class DisplayResolutionsTests {
    [Fact]
    public void Recommend_IsTheMonitorMaxWhenItMeetsTheFloor() {
        Assert.Equal("1920x1080", DisplayResolutions.Recommend(1920, 1080));
        Assert.Equal("2560x1440", DisplayResolutions.Recommend(2560, 1440));
        Assert.Equal("3840x2160", DisplayResolutions.Recommend(3840, 2160));
        Assert.Equal("1920x1200", DisplayResolutions.Recommend(1920, 1200));
        Assert.Equal("3440x1440", DisplayResolutions.Recommend(3440, 1440));
        Assert.Equal(DisplayResolutions.Hd, DisplayResolutions.Recommend(1600, 900));
    }

    [Fact]
    public void OptionsFor_AddsNativeWhenItIsNotAPreset() {
        var ultra = DisplayResolutions.OptionsFor(3440, 1440);
        Assert.Equal(["1920x1080", "2560x1440", "3440x1440"], ultra);
        var fourK = DisplayResolutions.OptionsFor(3840, 2160);
        Assert.Equal(["1920x1080", "2560x1440", "3840x2160"], fourK);
        var hd = DisplayResolutions.OptionsFor(1920, 1080);
        Assert.Equal(["1920x1080"], hd);
    }

    [Fact]
    public void OptionsFor_DropsModesLargerThanThisMonitor() {
        var ids = DisplayResolutions.OptionsFor(1920, 1080, [(2560, 1440), (3840, 2160)]);
        Assert.Equal(["1920x1080"], ids);
        Assert.DoesNotContain("2560x1440", ids);
    }

    [Fact]
    public void OptionsFor_KeepsExtrasThatFitThisMonitor() {
        var ids = DisplayResolutions.OptionsFor(3840, 2160, [(2560, 1440), (1920, 1080)]);
        Assert.Contains("1920x1080", ids);
        Assert.Contains("2560x1440", ids);
        Assert.Contains("3840x2160", ids);
    }

    [Fact]
    public void OptionsFor_KeepsCurrentIfItStillFits() {
        var ids = DisplayResolutions.OptionsFor(2560, 1440, "1920x1080");
        Assert.Contains("1920x1080", ids);
        Assert.Contains("2560x1440", ids);
    }

    [Fact]
    public void ClampToNative_KeepsFitAndSnapsWhenTooBig() {
        Assert.Equal("1920x1080", DisplayResolutions.ClampToNative("1920x1080", 2560, 1440));
        Assert.Equal("2560x1440", DisplayResolutions.ClampToNative("3840x2160", 2560, 1440));
        Assert.Equal("1920x1080", DisplayResolutions.ClampToNative("nope", 1920, 1080));
    }

    [Fact]
    public void UiScaleClamped_NeverGrowsWithResolution() {
        Assert.Equal(1f, DisplayResolutions.UiScaleClamped("3840x2160", 1920, 1080));
        Assert.Equal(1f, DisplayResolutions.UiScaleClamped("2560x1440", 2560, 1440));
        Assert.Equal(1f, DisplayResolutions.UiScaleClamped("5120x2160", 5120, 2160));
        Assert.Equal(1f, DisplayResolutions.UiScaleClamped("1920x1080", 3840, 2160));
    }

    [Fact]
    public void UiScale_StaysOneAtOrAbove1080p() {
        Assert.Equal(1f, DisplayResolutions.UiScale(1920, 1080));
        Assert.Equal(1f, DisplayResolutions.UiScale(DisplayResolutions.Hd));
        Assert.Equal(1f, DisplayResolutions.UiScale(2560, 1440));
        Assert.Equal(1f, DisplayResolutions.UiScale(3840, 2160));
        Assert.Equal(1f, DisplayResolutions.UiScale(5120, 2160));
        Assert.True(DisplayResolutions.UiScale(1280, 720) < 1f);
    }
}
