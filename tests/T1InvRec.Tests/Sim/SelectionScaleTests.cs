using System.Diagnostics;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Snapshots;

namespace T1InvRec.Tests.Sim;

public sealed class SelectionScaleTests {
    [Fact]
    public void Classify_8000Selected_IsCheap() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var units = new List<SnapshotUnit>(8000);
        var selected = new HashSet<int>();
        for (var i = 0; i < 8000; i++) {
            var id = i + 1;
            units.Add(new SnapshotUnit(
                new EntityId(id), 0, "naaf_sentinel_tank", 0, 0, 400, 400, 0, 0, false));
            selected.Add(id);
        }

        SelectionScan.Classify(units, selected, pack.Registry);
        var sw = Stopwatch.StartNew();
        SelectionScan.Flags flags = default;
        for (var n = 0; n < 10; n++) {
            flags = SelectionScan.Classify(units, selected, pack.Registry);
        }

        sw.Stop();
        Assert.True(flags.Combat);
        Assert.False(flags.Harvester);
        Assert.True(sw.ElapsedMilliseconds < 50, $"10× classify 8000 selected took {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Classify_AgreesWithNestedScan() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var units = new List<SnapshotUnit>(256);
        var selected = new HashSet<int>();
        for (var i = 0; i < 256; i++) {
            var id = i + 1;
            units.Add(new SnapshotUnit(
                new EntityId(id), 0, "naaf_sentinel_tank", 0, 0, 400, 400, 0, 0, false));
            selected.Add(id);
        }

        var nested = selected.Any(id => units.Any(u => u.Id.Value == id && !pack.Registry.Unit(u.DefId).CanHarvest));
        var flags = SelectionScan.Classify(units, selected, pack.Registry);
        Assert.True(nested);
        Assert.True(flags.Combat);
        Assert.False(flags.Harvester);
    }

    [Fact]
    public void CollectWorldAabb_SpatialMatchesLinear() {
        var units = new List<SnapshotUnit>(256);
        for (var i = 0; i < 256; i++) {
            var x = (i % 16) * 1024 + 512;
            var y = (i / 16) * 1024 + 512;
            units.Add(new SnapshotUnit(new EntityId(i + 1), 0, "naaf_sentinel_tank", x, y, 400, 400, 0, 0, false));
        }

        var spatial = new SnapshotSpatial();
        spatial.Rebuild(units, 16, 16);
        var viaGrid = new List<int>();
        var viaScan = new List<int>();
        SelectionScan.CollectWorldAabb(units, spatial, 0, 0, 4096, 4096, _ => true, viaGrid);
        SelectionScan.CollectWorldAabb(units, null, 0, 0, 4096, 4096, _ => true, viaScan);
        viaGrid.Sort();
        viaScan.Sort();
        Assert.Equal(viaScan, viaGrid);
        Assert.True(viaGrid.Count > 0);
    }
}
