namespace T1InvRec.Data.Hardware;

/// <summary>Studio hardware rank returned to the game (and cached locally).</summary>
public sealed class SystemRankResult {
    public string Fingerprint { get; set; } = "";
    public string CpuName { get; set; } = "";
    public string GpuName { get; set; } = "";
    public int RamMegabytes { get; set; }
    public List<HardwareDisplay> Displays { get; set; } = [];
    public int CpuRank { get; set; }
    public int GpuRank { get; set; }
    public int RamRank { get; set; }
    public int DisplayRank { get; set; }
    public double CatalogAverage { get; set; }
    public int PeerRank { get; set; }
    public double Overall { get; set; }
    public string Tag { get; set; } = "";
    public string Title { get; set; } = "";

    public bool HasTag => !string.IsNullOrWhiteSpace(Tag);

    public HardwareProfile ToProfile() {
        return new HardwareProfile {
            CpuName = CpuName,
            GpuName = GpuName,
            RamMegabytes = RamMegabytes,
            Displays = Displays.Select(d => new HardwareDisplay {
                Width = d.Width,
                Height = d.Height,
                Primary = d.Primary
            }).ToList()
        };
    }

    public static SystemRankResult From(
        HardwareProfile profile,
        int cpuRank,
        int gpuRank,
        int ramRank,
        int displayRank,
        int peerRank) {
        var catalog = SystemRankCatalog.CatalogAverage(cpuRank, gpuRank, ramRank, displayRank);
        var overall = SystemRankCatalog.Blend(catalog, peerRank);
        var tag = SystemRankCatalog.TagFromOverall(overall);
        return new SystemRankResult {
            Fingerprint = profile.Fingerprint,
            CpuName = profile.CpuName,
            GpuName = profile.GpuName,
            RamMegabytes = profile.RamMegabytes,
            Displays = profile.Displays,
            CpuRank = SystemRankCatalog.ClampScore(cpuRank),
            GpuRank = SystemRankCatalog.ClampScore(gpuRank),
            RamRank = SystemRankCatalog.ClampScore(ramRank),
            DisplayRank = SystemRankCatalog.ClampScore(displayRank),
            CatalogAverage = catalog,
            PeerRank = SystemRankCatalog.ClampScore(peerRank),
            Overall = overall,
            Tag = tag,
            Title = SystemRankCatalog.Title(tag)
        };
    }
}
