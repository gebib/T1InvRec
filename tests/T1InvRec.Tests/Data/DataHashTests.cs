using T1InvRec.Data.Hashing;
using T1InvRec.Data.Loading;

namespace T1InvRec.Tests.Data;

public sealed class DataHashTests {
    [Fact]
    public void DataHash_IsStableForSamePack() {
        var service = new DataHashService();
        var a = service.Compute(TestPaths.ContentRoot);
        var b = service.Compute(TestPaths.ContentRoot);
        Assert.Equal(64, a.Length);
        Assert.Equal(a, b);
    }

    [Fact]
    public void SimulationHash_IsStableForSameBalance() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var service = new SimulationHashService();
        var a = service.Compute(pack.Registry.Pack, pack.Registry.Balance);
        var b = service.Compute(pack.Registry.Pack, pack.Registry.Balance);
        Assert.Equal(a, b);
        Assert.Equal(pack.SimulationHash, a);
    }

    [Fact]
    public void DataHash_ChangesWhenJsonChanges() {
        var original = new DataHashService().Compute(TestPaths.ContentRoot);
        var temp = Path.Combine(Path.GetTempPath(), "t1invrec-hash-" + Guid.NewGuid().ToString("N"));
        CopyPackFiles(TestPaths.ContentRoot, temp);
        try {
            var unitsPath = Path.Combine(temp, "Data", "units.json");
            File.AppendAllText(unitsPath, "\n");
            var changed = new DataHashService().Compute(temp);
            Assert.NotEqual(original, changed);
        } finally {
            if (Directory.Exists(temp)) {
                Directory.Delete(temp, recursive: true);
            }
        }
    }

    private static void CopyPackFiles(string source, string dest) {
        foreach (var relativeDir in new[] { "Data", "Maps" }) {
            var from = Path.Combine(source, relativeDir);
            foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories)) {
                var rel = Path.GetRelativePath(source, file);
                var target = Path.Combine(dest, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }
    }
}
