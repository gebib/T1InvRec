using T1InvRec.Data.Hardware;

namespace T1InvRec.Tests.Data;

public sealed class SystemRankCatalogTests {
    [Fact]
    public void TagFromOverall_ClampsToUhL1AndLeL5() {
        Assert.Equal("UH-L1", SystemRankCatalog.TagFromOverall(1));
        Assert.Equal("UH-L1", SystemRankCatalog.TagFromOverall(0));
        Assert.Equal("LE-L5", SystemRankCatalog.TagFromOverall(10));
        Assert.Equal("LE-L5", SystemRankCatalog.TagFromOverall(99));
    }

    [Fact]
    public void TagFromOverall_UhL5IsFollowedByHeL1() {
        Assert.Equal("UH-L5", SystemRankCatalog.TagFromOverall(1 + 4 * 9.0 / 19.0));
        Assert.Equal("HE-L1", SystemRankCatalog.TagFromOverall(1 + 5 * 9.0 / 19.0));
    }

    [Fact]
    public void BlendThenTag_BestCatalogAndPeer_IsUltraHigh() {
        var overall = SystemRankCatalog.Blend(1, 1);
        Assert.Equal("UH-L1", SystemRankCatalog.TagFromOverall(overall));
        Assert.Equal(SystemRankCatalog.UltraColor, SystemRankCatalog.Color("UH-L1"));
        Assert.Equal(SystemRankCatalog.HighColor, SystemRankCatalog.Color("HE-L3"));
        Assert.Equal(SystemRankCatalog.MidColor, SystemRankCatalog.Color("MR-L1"));
        Assert.Equal(SystemRankCatalog.LowColor, SystemRankCatalog.Color("LE-L5"));
    }

    [Fact]
    public void PeerBand_SoloKeepsCatalogAverage() {
        Assert.Equal(3, SystemRankCatalog.PeerBand(0, 1, 3.2));
        Assert.Equal(1, SystemRankCatalog.PeerBand(0, 10, 4));
        Assert.Equal(10, SystemRankCatalog.PeerBand(9, 10, 4));
    }

    [Fact]
    public void Ordinal_UsesEnglishSuffix() {
        Assert.Equal("1ST", SystemRankCatalog.Ordinal(1));
        Assert.Equal("2ND", SystemRankCatalog.Ordinal(2));
        Assert.Equal("3RD", SystemRankCatalog.Ordinal(3));
        Assert.Equal("4TH", SystemRankCatalog.Ordinal(4));
        Assert.Equal("10TH", SystemRankCatalog.Ordinal(10));
    }

    [Fact]
    public void Callsign_HidesPrefixWhenAsked() {
        Assert.Equal("[UH-L5]Saleall", CallsignFormat.Shown("Saleall", "UH-L5", hidePrefix: false));
        Assert.Equal("Saleall", CallsignFormat.Shown("Saleall", "UH-L5", hidePrefix: true));
        Assert.True(CallsignFormat.TrySplit("[HE-L1]Nova", out var tag, out var nick));
        Assert.Equal("HE-L1", tag);
        Assert.Equal("Nova", nick);
    }

    [Fact]
    public void HardwareFingerprint_ChangesWhenGpuChanges() {
        var a = new HardwareProfile {
            CpuName = "Intel",
            GpuName = "RTX 3070",
            RamMegabytes = 32768,
            Displays = [new HardwareDisplay { Width = 1920, Height = 1080, Primary = true }]
        };
        var b = new HardwareProfile {
            CpuName = a.CpuName,
            GpuName = "RTX 4090",
            RamMegabytes = a.RamMegabytes,
            Displays = a.Displays
        };
        Assert.False(a.SameAs(b));
        Assert.True(a.SameAs(new HardwareProfile {
            CpuName = " intel ",
            GpuName = "rtx 3070",
            RamMegabytes = 32768,
            Displays = [new HardwareDisplay { Width = 1920, Height = 1080 }]
        }));
    }
}
