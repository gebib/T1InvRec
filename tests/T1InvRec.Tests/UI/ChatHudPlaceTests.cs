using Microsoft.Xna.Framework;
using T1InvRec.UI.Core;
using T1InvRec.UI.HUD;

namespace T1InvRec.Tests.UI;

public sealed class ChatHudPlaceTests {
    [Fact]
    public void SitsInBottomLeft_OfTheWorldPane() {
        var width = ChatHudPlace.Width(1920, 336, 1f);
        var pad = ChatHudPlace.Pad(1f);
        Assert.Equal(ChatHudPlace.EdgePadDesign, pad);
        Assert.Equal((int)MathF.Round((1920 - 336) * 0.32f), width);
        Assert.True(pad + width <= 1920 - 336);
        Assert.True(width < ChatHudPlace.A4TypeAreaPx);
    }

    [Fact]
    public void WiderWindow_GrowsWithTheWorldPane_UntilA4() {
        var hd = ChatHudPlace.Width(1920, 336, 1f);
        var wide = ChatHudPlace.Width(2560, 336, 1f);
        Assert.True(wide > hd);
        Assert.True(ChatHudPlace.Pad(1f) + wide <= 2560 - 336);
        Assert.Equal(ChatHudPlace.A4TypeAreaPx, ChatHudPlace.Width(5120, 336, 1f));
        Assert.Equal(ChatHudPlace.A4TypeAreaPx, ChatHudPlace.Width(2560, 336, 1f));
    }

    [Fact]
    public void Width_NeverExceedsA4TypeColumn() {
        Assert.True(ChatHudPlace.Width(1920, 336, 1f) <= ChatHudPlace.MaxColumn(1f));
        Assert.Equal(ChatHudPlace.MaxColumn(1f), ChatHudPlace.Width(3840, 336, 1f));
        Assert.Equal(ChatHudPlace.MaxColumn(2f), ChatHudPlace.Width(5120, 336, 2f));
    }

    [Fact]
    public void TextStartsInsideConventionalPad() {
        Assert.Equal(24, ChatHudPlace.Pad(1f));
        Assert.Equal(10, ChatHudPlace.TextInset(1f));
        Assert.Equal(34, ChatHudPlace.Pad(1f) + ChatHudPlace.TextInset(1f));
    }

    [Fact]
    public void UiScale_GrowsPadAndMinimumWidth() {
        Assert.Equal(48, ChatHudPlace.Pad(2f));
        Assert.Equal(720, ChatHudPlace.Px(360, 2f));
        Assert.Equal(UiType.Caption * 2f, ChatHudPlace.TypeScale(2f), 3);
    }

    [Fact]
    public void SafePane_IsWorldPane_WhenBlueCoversTheWindow() {
        var pane = ChatHudPlace.WorldPane(1920, 1080, 336);
        var blue = new Rectangle(-2000, -1000, 8000, 5000);
        Assert.Equal(pane, ChatHudPlace.SafePane(1920, 1080, 336, blue));
        Assert.Equal(1584, pane.Width);
    }

    [Fact]
    public void SafePane_ClipsToTheOnScreenBlueRect() {
        var blue = new Rectangle(400, 200, 800, 600);
        var pane = ChatHudPlace.SafePane(1920, 1080, 336, blue);
        Assert.Equal(blue, pane);
        var width = Math.Min(
            ChatHudPlace.Width(1920, 336, 1f),
            pane.Width - ChatHudPlace.Pad(1f) * 2);
        Assert.True(pane.X + ChatHudPlace.Pad(1f) + width <= pane.Right - ChatHudPlace.Pad(1f));
    }

    [Fact]
    public void ViewAabb_FromBlueCorners() {
        var aabb = ChatHudPlace.ViewAabb([
            new Vector2(10.2f, 20.8f),
            new Vector2(110.9f, 20.1f),
            new Vector2(110.0f, 80.4f),
            new Vector2(10.0f, 80.0f)
        ]);
        Assert.Equal(new Rectangle(10, 20, 101, 61), aabb);
    }

    [Fact]
    public void LogHeight_IsAShareOfTheGameWindow() {
        var idleHd = ChatHudPlace.LogLineCount(1080, 1f, open: false);
        var openHd = ChatHudPlace.LogLineCount(1080, 1f, open: true);
        var idleTall = ChatHudPlace.LogLineCount(1440, 1f, open: false);
        Assert.True(idleHd >= 8, $"idle 1080p should fit a long wrap, got {idleHd}");
        Assert.True(openHd > idleHd, "open scrollback is taller than the live overlay");
        Assert.True(idleTall > idleHd, "taller window yields more live-feed lines");
        var line = UiTypeface.LineBox(ChatHudPlace.TypeScale(1f));
        Assert.Equal(
            (int)MathF.Round(idleHd * line),
            ChatHudPlace.LogHeight(1080, 1f, open: false));
        Assert.InRange(idleHd * line / 1080f, 0.18f, 0.26f);
        Assert.InRange(openHd * line / 1080f, 0.24f, 0.32f);
    }
}
