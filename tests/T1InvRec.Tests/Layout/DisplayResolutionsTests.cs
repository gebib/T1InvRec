using T1InvRec.Data.Layout;

namespace T1InvRec.Tests.Layout;

public sealed class DisplayResolutionsTests {
    [Fact]
    public void Recommend_PicksLargestThatFitsNative() {
        Assert.Equal(DisplayResolutions.Hd, DisplayResolutions.Recommend(1920, 1080));
        Assert.Equal(DisplayResolutions.Qhd, DisplayResolutions.Recommend(2560, 1440));
        Assert.Equal(DisplayResolutions.Uhd, DisplayResolutions.Recommend(3840, 2160));
        Assert.Equal(DisplayResolutions.Hd, DisplayResolutions.Recommend(1920, 1200));
        Assert.Equal(DisplayResolutions.Qhd, DisplayResolutions.Recommend(3440, 1440));
        Assert.Equal(DisplayResolutions.Hd, DisplayResolutions.Recommend(1600, 900));
    }

    [Fact]
    public void UiScale_IsUniformVersus1080p() {
        Assert.Equal(1f, DisplayResolutions.UiScale(1920, 1080));
        Assert.Equal(1f, DisplayResolutions.UiScale(DisplayResolutions.Hd));
        Assert.Equal(1440 / 1080f, DisplayResolutions.UiScale(2560, 1440), 5);
        Assert.Equal(2f, DisplayResolutions.UiScale(3840, 2160));
    }
}
