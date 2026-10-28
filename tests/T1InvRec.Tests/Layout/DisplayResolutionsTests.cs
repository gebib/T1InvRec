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
    public void OptionsFor_KeepsCurrentIfItStillFits() {
        var ids = DisplayResolutions.OptionsFor(2560, 1440, "1920x1080");
        Assert.Contains("1920x1080", ids);
        Assert.Contains("2560x1440", ids);
    }

    [Fact]
    public void UiScale_IsUniformVersus1080p() {
        Assert.Equal(1f, DisplayResolutions.UiScale(1920, 1080));
        Assert.Equal(1f, DisplayResolutions.UiScale(DisplayResolutions.Hd));
        Assert.Equal(1440 / 1080f, DisplayResolutions.UiScale(2560, 1440), 5);
        Assert.Equal(2f, DisplayResolutions.UiScale(3840, 2160));
    }
}
