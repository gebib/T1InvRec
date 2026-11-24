using T1InvRec.Data.Debug;

namespace T1InvRec.Tests.Debug;

public sealed class BootVitalsTests {
    [Fact]
    public void Format_IncludesDisplayHashesAndCaps() {
        var lines = BootVitals.Format(new BootVitalsSnapshot {
            Version = "T1InvRec 0.0.0",
            StudioProfiler = true,
            ContentRoot = @"C:\game",
            DataHash = "abc123",
            SimulationHash = "def456",
            Locale = "en",
            DisplayIndex = 1,
            DisplayWidth = 2560,
            DisplayHeight = 1440,
            RecommendedResolution = "2560x1440",
            SettingsResolution = "2560x1440",
            DisplayMode = "Windowed",
            VSync = true,
            GraphicsQuality = "Medium",
            BackBufferWidth = 2560,
            BackBufferHeight = 1440,
            WindowWidth = 2560,
            WindowHeight = 1440,
            UiScale = 1440 / 1080f,
            GpuName = "Test GPU",
            CpuName = "Test CPU",
            RamGigabytes = 32,
            Displays = "2560x1440 (window)",
            RankTag = "UH-L5",
            Persona = "WorkStation",
            SteamId = "76561198000000001",
            StudioUrl = "http://127.0.0.1:5055",
            PlayableCap = 8000,
            HardCap = 10000,
            EnforceHardCap = true,
            FogOfWar = true
        });
        var text = string.Join('\n', lines);
        Assert.Contains("boot vitals", text, StringComparison.Ordinal);
        Assert.Contains("2560x1440", text, StringComparison.Ordinal);
        Assert.Contains("abc123", text, StringComparison.Ordinal);
        Assert.Contains("def456", text, StringComparison.Ordinal);
        Assert.Contains("Test GPU", text, StringComparison.Ordinal);
        Assert.Contains("playable 8000", text, StringComparison.Ordinal);
        Assert.Contains("studio-profiler=on", text, StringComparison.Ordinal);
        Assert.StartsWith("========", lines[0]);
        Assert.Equal("=====================================", lines[^1]);
    }
}
