using T1InvRec.UI.Core;
using T1InvRec.UI.HUD;

namespace T1InvRec.Tests.UI;

public sealed class ChatHudPlaceTests {
    [Fact]
    public void SitsInBottomLeft_OfTheWorldPane() {
        var width = ChatHudPlace.Width(1920, 336, 1f);
        var pad = ChatHudPlace.Pad(1f);
        Assert.Equal(28, pad);
        Assert.Equal((int)MathF.Round((1920 - 336) * 0.32f), width);
        Assert.True(pad + width <= 1920 - 336);
    }

    [Fact]
    public void WiderWindow_GrowsWithTheWorldPane() {
        var hd = ChatHudPlace.Width(1920, 336, 1f);
        var wide = ChatHudPlace.Width(2560, 336, 1f);
        Assert.True(wide > hd);
        Assert.True(ChatHudPlace.Pad(1f) + wide <= 2560 - 336);
    }

    [Fact]
    public void UiScale_GrowsPadAndMinimumWidth() {
        Assert.Equal(56, ChatHudPlace.Pad(2f));
        Assert.Equal(720, ChatHudPlace.Px(360, 2f));
        Assert.Equal(UiType.Caption * 2f, ChatHudPlace.TypeScale(2f), 3);
    }
}
