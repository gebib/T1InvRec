namespace T1InvRec.Data.Hardware;

/// <summary>One connected monitor as collected at boot.</summary>
public sealed class HardwareDisplay {
    public int Width { get; set; }
    public int Height { get; set; }
    public bool Primary { get; set; }

    public string Id => Width + "x" + Height;
}

/// <summary>
///     Local snapshot of the machine the game is running on. Compared every launch;
///     a fingerprint change triggers a new studio hardware rank.
/// </summary>
public sealed class HardwareProfile {
    public string CpuName { get; set; } = "";
    public string GpuName { get; set; } = "";
    public int RamMegabytes { get; set; }
    public List<HardwareDisplay> Displays { get; set; } = [];

    public string Fingerprint => Canonical();

    public int RamGigabytes {
        get {
            if (RamMegabytes <= 0) {
                return 0;
            }

            return Math.Max(1, (RamMegabytes + 512) / 1024);
        }
    }

    public HardwareDisplay? PrimaryDisplay =>
        Displays.FirstOrDefault(d => d.Primary) ?? Displays.FirstOrDefault();

    public (int Width, int Height) LargestDisplay {
        get {
            var bestW = 0;
            var bestH = 0;
            foreach (var display in Displays) {
                if ((long)display.Width * display.Height > (long)bestW * bestH) {
                    bestW = display.Width;
                    bestH = display.Height;
                }
            }

            return (bestW, bestH);
        }
    }

    public bool SameAs(HardwareProfile? other) {
        return other is not null
               && string.Equals(Fingerprint, other.Fingerprint, StringComparison.Ordinal);
    }

    public string Canonical() {
        var displays = Displays
            .OrderBy(d => d.Width)
            .ThenBy(d => d.Height)
            .Select(d => d.Width.ToString() + "x" + d.Height.ToString());
        return string.Join('|', [
            (CpuName ?? "").Trim().ToUpperInvariant(),
            (GpuName ?? "").Trim().ToUpperInvariant(),
            Math.Max(0, RamMegabytes).ToString(),
            string.Join(',', displays)
        ]);
    }
}
