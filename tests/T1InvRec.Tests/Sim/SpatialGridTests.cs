using T1InvRec.Data.World;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class SpatialGridTests {
    [Fact]
    public void GetNearby_FindsCloseUnit_AndSkipsFarUnit() {
        var grid = new SpatialGrid(16, 16);
        var origin = Unit(1, 512, 512);
        var close = Unit(2, 512 + 400, 512);
        var far = Unit(3, 512 + WorldMetrics.UnitsPerTile * 8, 512);
        grid.Rebuild([origin, close, far]);
        var hits = new List<UnitState>(8);
        grid.GetNearby(origin.Position.X, origin.Position.Y, 800, hits);
        Assert.Contains(hits, u => u.Id.Value == origin.Id.Value);
        Assert.Contains(hits, u => u.Id.Value == close.Id.Value);
        Assert.DoesNotContain(hits, u => u.Id.Value == far.Id.Value);
    }

    [Fact]
    public void GetNearby_CoversNeighborCells() {
        var cell = WorldMetrics.UnitsPerTile;
        var grid = new SpatialGrid(16, 16, cell);
        var a = Unit(1, cell / 2, cell / 2);
        var b = Unit(2, cell + cell / 2, cell / 2);
        grid.Rebuild([a, b]);
        var hits = new List<UnitState>(8);
        grid.GetNearby(a.Position.X, a.Position.Y, cell, hits);
        Assert.Equal(2, hits.Count);
    }

    [Fact]
    public void GetNearby_MatchesBruteForceWithinRadius() {
        var grid = new SpatialGrid(16, 16);
        var rng = new Random(1);
        var units = new List<UnitState>(80);
        for (var i = 1; i <= 80; i++) {
            units.Add(Unit(i, rng.Next(0, 16 * WorldMetrics.UnitsPerTile), rng.Next(0, 16 * WorldMetrics.UnitsPerTile)));
        }

        grid.Rebuild(units);
        var origin = units[0];
        const int radius = 900;
        var hits = new List<UnitState>(32);
        grid.GetNearby(origin.Position.X, origin.Position.Y, radius, hits);
        var got = hits.Select(u => u.Id.Value).ToArray();
        var expect = units
            .Where(u => (u.Position - origin.Position).LengthSquared <= (long)radius * radius)
            .Select(u => u.Id.Value)
            .OrderBy(v => v)
            .ToArray();
        Assert.Equal(expect, got);
    }

    [Fact]
    public void GetNearby_IsSortedById() {
        var grid = new SpatialGrid(8, 8);
        grid.Rebuild([Unit(9, 100, 100), Unit(2, 120, 100), Unit(5, 140, 100)]);
        var hits = new List<UnitState>(8);
        grid.GetNearby(120, 100, 80, hits);
        Assert.Equal(new[] { 2, 5, 9 }, hits.Select(u => u.Id.Value).ToArray());
    }

    [Fact]
    public void Relocate_MovesUnitToNewCell() {
        var cell = WorldMetrics.UnitsPerTile;
        var grid = new SpatialGrid(16, 16, cell);
        var unit = Unit(1, cell / 2, cell / 2);
        grid.Rebuild([unit]);
        unit.Position = new FixedVector2(cell * 3 + cell / 2, cell / 2);
        grid.Relocate(unit);
        var old = new List<UnitState>(4);
        var now = new List<UnitState>(4);
        grid.GetNearby(cell / 2, cell / 2, 64, old);
        grid.GetNearby(unit.Position.X, unit.Position.Y, 64, now);
        Assert.DoesNotContain(old, u => u.Id.Value == 1);
        Assert.Contains(now, u => u.Id.Value == 1);
    }

    [Fact]
    public void Rebuild_SkipsWrecks() {
        var grid = new SpatialGrid(8, 8);
        var live = Unit(1, 200, 200);
        var wreck = Unit(2, 220, 200);
        wreck.WreckTicks = 10;
        grid.Rebuild([live, wreck]);
        var hits = new List<UnitState>(8);
        grid.GetNearby(200, 200, 80, hits);
        Assert.Single(hits);
        Assert.Equal(1, hits[0].Id.Value);
    }

    [Fact]
    public void GetNearby_DoesNotAllocateAfterWarmup() {
        var grid = new SpatialGrid(32, 32);
        var units = new List<UnitState>(48);
        for (var i = 1; i <= 48; i++) {
            units.Add(Unit(i, (i * 97) % (20 * WorldMetrics.UnitsPerTile), (i * 53) % (20 * WorldMetrics.UnitsPerTile)));
        }

        var hits = new List<UnitState>(48);
        grid.Rebuild(units);
        grid.GetNearby(units[0].Position.X, units[0].Position.Y, 1200, hits);
        for (var i = 0; i < 8; i++) {
            grid.Rebuild(units);
            grid.GetNearby(units[i % units.Count].Position.X, units[i % units.Count].Position.Y, 1200, hits);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 64; i++) {
            grid.Rebuild(units);
            grid.GetNearby(units[i % units.Count].Position.X, units[i % units.Count].Position.Y, 1200, hits);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated == 0, $"warm Rebuild/GetNearby allocated {allocated} bytes");
    }

    [Fact]
    public void Relocate_RepeatedMoves_DoesNotOverflowTouched() {
        var grid = new SpatialGrid(24, 24);
        var units = new List<UnitState>(64);
        for (var i = 1; i <= 64; i++) {
            units.Add(Unit(i, 64, 64));
        }

        grid.Rebuild(units);
        for (var step = 0; step < 80; step++) {
            foreach (var unit in units) {
                unit.Position = new FixedVector2(unit.Position.X + WorldMetrics.UnitsPerTile, unit.Position.Y);
                grid.Relocate(unit);
            }
        }

        var hits = new List<UnitState>(64);
        grid.GetNearby(units[0].Position.X, units[0].Position.Y, WorldMetrics.UnitsPerTile * 4, hits);
        Assert.True(hits.Count > 0);
    }

    [Fact]
    public void GetNearby_UnsortedKeepsCount() {
        var grid = new SpatialGrid(8, 8);
        grid.Rebuild([Unit(9, 100, 100), Unit(2, 120, 100), Unit(5, 140, 100)]);
        var hits = new List<UnitState>(8);
        grid.GetNearby(120, 100, 80, hits, sort: false);
        Assert.Equal(3, hits.Count);
        Assert.Contains(hits, u => u.Id.Value == 2);
        Assert.Contains(hits, u => u.Id.Value == 5);
        Assert.Contains(hits, u => u.Id.Value == 9);
    }

    [Fact]
    public void EachPair_EmitsUniqueIdOrderedPairs_AndCapsPartners() {
        var grid = new SpatialGrid(8, 8);
        var units = new List<UnitState>(32);
        for (var i = 1; i <= 24; i++) {
            units.Add(Unit(i, 200, 200));
        }

        grid.Rebuild(units);
        var seen = new HashSet<(int, int)>();
        var stats = grid.EachPair(800, 4, (a, b) => {
            Assert.True(a.Id.Value < b.Id.Value);
            Assert.True(seen.Add((a.Id.Value, b.Id.Value)));
            return true;
        });

        Assert.Equal(24, stats.Units);
        Assert.True(stats.Pairs <= 24 * 4);
        Assert.True(stats.Pairs >= 24);
    }

    private static UnitState Unit(int id, int x, int y) {
        return new UnitState {
            Id = new EntityId(id),
            DefId = "probe",
            Position = new FixedVector2(x, y),
            Hp = 1
        };
    }
}

public sealed class TickBucketTests {
    [Fact]
    public void EveryTick_IsAlwaysDue() {
        Assert.True(TickBucket.Due(0, 0, TickBucket.EveryTick));
        Assert.True(TickBucket.Due(7, 99, TickBucket.EveryTick));
        Assert.True(TickBucket.Due(-1, -4, 0));
    }

    [Fact]
    public void VisionStride_SplitsEvenAndOddIds() {
        Assert.True(TickBucket.Due(0, 2, TickBucket.VisionStride));
        Assert.False(TickBucket.Due(0, 3, TickBucket.VisionStride));
        Assert.True(TickBucket.Due(1, 3, TickBucket.VisionStride));
        Assert.False(TickBucket.Due(1, 2, TickBucket.VisionStride));
    }

    [Fact]
    public void Stride_CoversEachIdOncePerRotation() {
        const int stride = 3;
        const int n = 300;
        var due = new int[stride];
        for (var tick = 0; tick < stride; tick++) {
            for (var id = 0; id < n; id++) {
                if (TickBucket.Due(tick, id, stride)) {
                    due[tick]++;
                }
            }
        }

        Assert.Equal(n, due.Sum());
        Assert.Equal(n / stride, due[0]);
        Assert.Equal(n / stride, due[1]);
        Assert.Equal(n / stride, due[2]);
    }

    [Fact]
    public void TickLoop_ReturnsZeroOnValleyRenderFrames() {
        var loop = new SimulationTickLoop(10);
        Assert.Equal(1, loop.Consume(0.10));
        Assert.Equal(0, loop.Consume(0.001));
        Assert.Equal(0, loop.Consume(0.001));
    }

    [Fact]
    public void TickLoop_RenderAlpha_TracksLeftoverIntoTheNextTick() {
        var loop = new SimulationTickLoop(10);
        Assert.Equal(1, loop.Consume(0.10));
        Assert.Equal(0f, loop.RenderAlpha, 3);
        Assert.Equal(0, loop.Consume(0.05));
        Assert.Equal(0.5f, loop.RenderAlpha, 3);
        Assert.Equal(0, loop.Consume(0.04));
        Assert.InRange(loop.RenderAlpha, 0.89f, 0.91f);
        Assert.Equal(1, loop.Consume(0.02));
        Assert.InRange(loop.RenderAlpha, 0.09f, 0.11f);
    }

    [Fact]
    public void TickLoop_DropsSurplusAfterCatchUpCap() {
        var loop = new SimulationTickLoop(10);
        Assert.Equal(8, loop.Consume(2.0));
        Assert.True(loop.LastRequested >= 8);
        Assert.True(loop.HitCatchUpCap);
        Assert.True(loop.Accumulator < loop.TickDuration);
        Assert.Equal(1, loop.Consume(0.10));
        Assert.False(loop.HitCatchUpCap);
        Assert.Equal(1, loop.LastExecuted);
    }

    [Fact]
    public void TickLoop_DoesNotCapWhenBacklogFits() {
        var loop = new SimulationTickLoop(10);
        Assert.Equal(2, loop.Consume(0.20));
        Assert.False(loop.HitCatchUpCap);
        Assert.Equal(2, loop.LastRequested);
    }
}
