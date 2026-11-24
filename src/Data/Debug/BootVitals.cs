namespace T1InvRec.Data.Debug;

/// <summary>One-shot Debug boot dump for the IDE terminal. Not Sim state.</summary>
public sealed class BootVitalsSnapshot {
    public string Version { get; init; } = "";
    public bool StudioProfiler { get; init; }
    public string ContentRoot { get; init; } = "";
    public string DataHash { get; init; } = "";
    public string SimulationHash { get; init; } = "";
    public string Locale { get; init; } = "";
    public int DisplayIndex { get; init; }
    public int DisplayWidth { get; init; }
    public int DisplayHeight { get; init; }
    public string RecommendedResolution { get; init; } = "";
    public string SettingsResolution { get; init; } = "";
    public string DisplayMode { get; init; } = "";
    public bool VSync { get; init; }
    public string GraphicsQuality { get; init; } = "";
    public int BackBufferWidth { get; init; }
    public int BackBufferHeight { get; init; }
    public int WindowWidth { get; init; }
    public int WindowHeight { get; init; }
    public float UiScale { get; init; } = 1f;
    public string GpuName { get; init; } = "";
    public string CpuName { get; init; } = "";
    public int RamGigabytes { get; init; }
    public string Displays { get; init; } = "";
    public string RankTag { get; init; } = "";
    public string Persona { get; init; } = "";
    public string SteamId { get; init; } = "";
    public string StudioUrl { get; init; } = "";
    public int PlayableCap { get; init; }
    public int HardCap { get; init; }
    public bool EnforceHardCap { get; init; }
    public bool FogOfWar { get; init; }
    public IReadOnlyList<string> Notes { get; init; } = [];
}

/// <summary>Formats <see cref="BootVitalsSnapshot"/> for Console / Trace.</summary>
public static class BootVitals {
    public static IReadOnlyList<string> Format(BootVitalsSnapshot snap) {
        var lines = new List<string> {
            "======== T1InvRec boot vitals ========",
            "version            " + Blank(snap.Version),
            "build              " + (snap.StudioProfiler ? "Debug  studio-profiler=on" : "Release  studio-profiler=off"),
            "cwd                " + Blank(snap.ContentRoot),
            "data_hash          " + Blank(snap.DataHash),
            "simulation_hash    " + Blank(snap.SimulationHash),
            "locale             " + Blank(snap.Locale),
            "display            #" + snap.DisplayIndex + "  " + snap.DisplayWidth + "x" + snap.DisplayHeight
                + " (window)  recommended " + Blank(snap.RecommendedResolution),
            "settings           " + Blank(snap.SettingsResolution) + "  " + Blank(snap.DisplayMode)
                + "  vsync=" + OnOff(snap.VSync) + "  quality=" + Blank(snap.GraphicsQuality),
            "backbuffer         " + snap.BackBufferWidth + "x" + snap.BackBufferHeight
                + "  window " + snap.WindowWidth + "x" + snap.WindowHeight
                + "  ui-scale=" + snap.UiScale.ToString("0.###"),
            "gpu                " + Blank(snap.GpuName),
            "cpu                " + Blank(snap.CpuName),
            "ram                " + (snap.RamGigabytes > 0 ? snap.RamGigabytes + " GB" : "(unknown)"),
            "displays           " + Blank(snap.Displays),
            "system rank        " + Blank(snap.RankTag),
            "persona            " + Blank(snap.Persona) + "  " + Blank(snap.SteamId),
            "studio             " + Blank(snap.StudioUrl) + "  (status after this block)",
            "unit cap           playable " + snap.PlayableCap + "  hard " + snap.HardCap
                + "  enforce=" + OnOff(snap.EnforceHardCap),
            "fog                " + OnOff(snap.FogOfWar)
        };
        foreach (var note in snap.Notes) {
            if (!string.IsNullOrWhiteSpace(note)) {
                lines.Add("note               " + note);
            }
        }

        lines.Add("=====================================");
        return lines;
    }

    private static string Blank(string? value) {
        return string.IsNullOrWhiteSpace(value) ? "(none)" : value.Trim();
    }

    private static string OnOff(bool value) {
        return value ? "on" : "off";
    }
}
