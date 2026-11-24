using T1InvRec.Data.Enums;
using T1InvRec.UI.Core;

namespace T1InvRec.Tests.UI;

public sealed class ChatLinePaintTests {
    [Fact]
    public void MatchPlain_FollowsPauseChatOrder() {
        var stamp = "18:23";
        var rank = ChatLinePaint.RankToken(FactionId.NAAF, 5);
        var plain = ChatLinePaint.Plain(stamp, rank, "Dragon Syndicate", "Phantom", "hello");
        Assert.Equal("18:23 [NA-L5] [Dragon Syndicate] Phantom: hello", plain);
        var runs = ChatLinePaint.Match(stamp, rank, ChatLinePaint.RankColor(FactionId.NAAF), "Dragon Syndicate", "Phantom", "hello");
        Assert.Equal(UiTheme.CyanSoft, runs[0].Color);
        Assert.Equal(UiTheme.Naaf, runs[1].Color);
        Assert.Equal(UiTheme.Orange, runs[^2].Color);
        Assert.Equal(UiTheme.Text, runs[^1].Color);
        Assert.Equal(plain, string.Concat(runs.Select(r => r.Text)));
    }

    [Fact]
    public void AcfRankTag_UsesRedFactionInk() {
        Assert.Equal("[AC-L4]", ChatLinePaint.RankToken(FactionId.ACF, 4));
        Assert.Equal(UiTheme.Acf, ChatLinePaint.RankColor(FactionId.ACF));
    }

    [Fact]
    public void MenuLine_ColorsHardwarePrefix() {
        var runs = ChatLinePaint.Menu("[UH-L5]Saleall: on my way");
        Assert.Equal("[UH-L5]", runs[0].Text);
        Assert.Equal(SystemRankPaint.Color("UH-L5"), runs[0].Color);
        Assert.Equal("Saleall:", runs[1].Text);
        Assert.Equal(UiTheme.Orange, runs[1].Color);
    }

    [Fact]
    public void MenuLine_CallsignOrange_BodySteel() {
        var runs = ChatLinePaint.Menu("LavaSoul: on my way");
        Assert.Equal("LavaSoul:", runs[0].Text);
        Assert.Equal(UiTheme.Orange, runs[0].Color);
        Assert.Equal(" on my way", runs[1].Text);
        Assert.Equal(UiTheme.Text, runs[1].Color);
    }

    [Fact]
    public void Slice_KeepsRunColorsAcrossAWrapCut() {
        var runs = ChatLinePaint.Match("18:23", "[NA-L5]", UiTheme.Naaf, "", "Phantom", "hello world");
        var plain = string.Concat(runs.Select(r => r.Text));
        var slice = ChatLinePaint.Slice(runs, 0, 10);
        Assert.Equal(plain[..10], string.Concat(slice.Select(r => r.Text)));
        Assert.Equal(runs[0].Color, slice[0].Color);
    }

    [Fact]
    public void FieldAndLog_ShareCaptionLineBox() {
        var line = UiTypeface.LineBox(UiType.Caption);
        Assert.Equal(UiType.SampleLineHeight, line, 3);
        UiDraw.HighlightBand(10, line, 3, 14, out var y, out var height);
        Assert.Equal(line, height, 3);
        var drawY = UiDraw.AlignInk(10, line, 3, 14);
        UiDraw.HighlightBand(drawY, line, 3, 14, out var bandY, out _);
        Assert.Equal(10, bandY, 3);
    }
}
