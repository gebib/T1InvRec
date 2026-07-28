using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;

namespace T1InvRec.Tests.Data;

public sealed class FormationLineTests {
    [Fact]
    public void CenterOut_PutsFirstIndexInTheMiddle() {
        Assert.Equal(new[] { 0 }, FormationLine.CenterOut(1));
        Assert.Equal(new[] { 0, 1 }, FormationLine.CenterOut(2));
        Assert.Equal(new[] { 2, 1, 3, 0, 4 }, FormationLine.CenterOut(5));
        Assert.Equal(new[] { 1, 2, 0, 3 }, FormationLine.CenterOut(4));
    }

    [Fact]
    public void LongLine_SpreadsEveryoneAlongTheStroke() {
        var tile = WorldMetrics.UnitsPerTile;
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(20 * tile, 0)
        };
        var members = Enumerable.Range(1, 10).Select(id => new FormationLine.Member(id, 1)).ToList();
        var slots = FormationLine.Place(poly, members, behindX: 10 * tile, behindY: 4 * tile);
        Assert.Equal(10, slots.Count);
        var xs = slots.Select(s => s.X).OrderBy(x => x).ToArray();
        Assert.InRange(xs[0], -tile / 2, tile);
        Assert.InRange(xs[^1], 19 * tile, 21 * tile);
        for (var i = 1; i < xs.Length; i++) {
            Assert.True(xs[i] - xs[i - 1] > tile, "long-line slots should sit more than a tile apart");
        }
    }

    [Fact]
    public void ShortLine_StacksExtraRanksBehind() {
        var tile = WorldMetrics.UnitsPerTile;
        var poly = new List<FormationLine.Point> {
            new(5 * tile, 5 * tile),
            new(6 * tile, 5 * tile)
        };
        var members = Enumerable.Range(1, 10).Select(id => new FormationLine.Member(id, 1)).ToList();
        var slots = FormationLine.Place(poly, members, behindX: 5 * tile, behindY: 12 * tile);
        Assert.Equal(10, slots.Count);
        var ys = slots.Select(s => s.Y).Distinct().OrderBy(y => y).ToArray();
        Assert.True(ys.Length >= 3, "a short stroke should grow extra ranks behind the line");
        Assert.True(ys[^1] > ys[0], "behind ranks should sit on the army side of the stroke");
    }

    [Fact]
    public void HeavierUnits_TakeFrontCenter() {
        var tile = WorldMetrics.UnitsPerTile;
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(10 * tile, 0)
        };
        var members = new List<FormationLine.Member> {
            new(1, 10),
            new(2, 80),
            new(3, 30),
            new(4, 20),
            new(5, 40)
        };
        var slots = FormationLine.Place(poly, members, behindX: 5 * tile, behindY: 4 * tile);
        var heavy = slots.First(s => s.Id == 2);
        Assert.InRange(heavy.X, 4 * tile, 6 * tile);
        Assert.InRange(heavy.Y, -tile / 2, tile / 2);
    }

    [Fact]
    public void Firepower_RanksTanksAheadOfInfantryAndHarvesters() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var tank = pack.Registry.Unit("naaf_sentinel_tank");
        var rifle = pack.Registry.Unit("naaf_ranger_squad");
        var harv = pack.Registry.Unit("naaf_extractor");
        var tankScore = FormationLine.Firepower(tank, pack.Registry.Weapon(tank.WeaponId));
        var rifleScore = FormationLine.Firepower(rifle, pack.Registry.Weapon(rifle.WeaponId));
        var harvScore = FormationLine.Firepower(harv, pack.Registry.Weapon(harv.WeaponId));
        Assert.True(tankScore > rifleScore);
        Assert.True(rifleScore > harvScore);
    }

    [Fact]
    public void TryAppend_SlowDrag_KeepsAddingFromLastCommit() {
        var poly = new List<FormationLine.Point>();
        FormationLine.TryAppend(poly, 0, 0);
        for (var x = 10; x <= 400; x += 10) {
            FormationLine.TryAppend(poly, x, 0);
        }

        Assert.True(poly.Count >= 8, "slow motion must accumulate samples from the last committed vertex, not per-frame delta");
        Assert.Equal(0, poly[0].X);
        Assert.InRange(poly[^1].X, 350, 400);
    }

    [Fact]
    public void TryAppend_LongStroke_DoesNotFreezeAtTheOldCap() {
        var poly = new List<FormationLine.Point>();
        for (var i = 0; i <= 250; i++) {
            FormationLine.TryAppend(poly, i * FormationLine.SampleStep, 0);
        }

        Assert.True(FormationLine.ArcLength(poly) > 96 * FormationLine.SampleStep);
        Assert.True(poly.Count < FormationLine.MaxRaw);
    }

    [Fact]
    public void TryAppend_VeryLongStroke_KeepsGrowing() {
        var poly = new List<FormationLine.Point>();
        for (var i = 0; i <= 12000; i++) {
            FormationLine.TryAppend(poly, i * FormationLine.SampleStep, 0);
        }

        Assert.True(poly.Count > 8192, "old raw-vertex cap must not freeze the stroke");
        Assert.InRange(poly[^1].X, 11900 * FormationLine.SampleStep, 12000 * FormationLine.SampleStep);
    }

    [Fact]
    public void Stamps_LongStroke_ReachesTheEnd() {
        var tile = WorldMetrics.UnitsPerTile;
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(80 * tile, 0)
        };
        var stamps = FormationLine.Stamps(poly);
        Assert.True(stamps.Max(s => s.X) > 78 * tile, "a long stroke must not stop mid-line");
    }

    [Fact]
    public void Stamps_FillAWideStippleBand() {
        var tile = WorldMetrics.UnitsPerTile;
        var poly = new List<FormationLine.Point> {
            new(0, 0),
            new(16 * tile, 0)
        };
        var stamps = FormationLine.Stamps(poly);
        Assert.True(stamps.Count > 40);
        var ys = stamps.Select(s => s.Y).ToArray();
        Assert.True(ys.Max() - ys.Min() >= FormationLine.StampPitchY, "band should be more than one lattice row");
    }

    [Fact]
    public void Stamps_SelfOverlap_DoesNotStackASecondDot() {
        var tile = WorldMetrics.UnitsPerTile;
        var once = FormationLine.Stamps([
            new(0, 0),
            new(20 * tile, 0)
        ]);
        var outAndBack = FormationLine.Stamps([
            new(0, 0),
            new(20 * tile, 0),
            new(0, 0)
        ]);
        Assert.InRange(outAndBack.Count, once.Count - 8, once.Count + 8);
        var keys = outAndBack.Select(s => ((long)s.X << 32) | (uint)s.Y).Distinct().Count();
        Assert.Equal(outAndBack.Count, keys);
    }

    [Fact]
    public void Stamps_HorizontalAndVertical_MatchOnScreen() {
        var tile = WorldMetrics.UnitsPerTile;
        var along = 24 * tile;
        var horizontal = FormationLine.Stamps([new(0, 0), new(along, 0)]);
        var vertical = FormationLine.Stamps([new(0, 0), new(0, along * 2)]);
        var delta = Math.Abs(horizontal.Count - vertical.Count);
        Assert.True(delta <= horizontal.Count / 4, "2:1 lattice should look as dense sideways as up-down");
    }

    [Fact]
    public void Stamps_FollowTheUserSquiggle() {
        var jagged = new List<FormationLine.Point> {
            new(0, 0),
            new(1000, 2000),
            new(2000, 0)
        };
        var stamps = FormationLine.Stamps(jagged);
        Assert.True(stamps.Max(s => s.Y) > 1500, "ribbon must climb the squiggle");
    }

    [Fact]
    public void Beads_FollowTheUserSquiggle() {
        var jagged = new List<FormationLine.Point> {
            new(0, 0),
            new(1000, 2000),
            new(2000, 0)
        };
        var beads = FormationLine.Beads(jagged, 200);
        Assert.True(beads.Count >= 8);
        Assert.Equal(0, beads[0].Y);
        Assert.True(beads.Max(p => p.Y) > 1500, "beads must climb the squiggle instead of flattening it");
        Assert.Equal(0, beads[^1].Y);
    }

    [Fact]
    public void Paint_KeepsTheUserSquiggle() {
        var jagged = new List<FormationLine.Point> {
            new(0, 0),
            new(1000, 2000),
            new(2000, 0)
        };
        var paint = FormationLine.Paint(jagged, 2000, 0);
        Assert.Equal(0, paint[0].Y);
        Assert.Equal(2000, paint[1].Y);
        Assert.Equal(0, paint[2].Y);
    }

    [Fact]
    public void PeelFarthest_TakesUnitsFurthestFromTheLine() {
        var line = new List<FormationLine.Point> { new(0, 0), new(10000, 0) };
        var free = new List<FormationLine.Transit> {
            new(1, FormationLine.DistToPoly(5000, 200, line)),
            new(2, FormationLine.DistToPoly(5000, 8000, line)),
            new(3, FormationLine.DistToPoly(5000, 400, line))
        };
        var peeled = FormationLine.PeelFarthest(free, 1);
        Assert.Equal(new[] { 2 }, peeled);
    }

    [Fact]
    public void Followers_AreTheSelectedUnitsEvenIfOthersAreSeated() {
        var squad = new List<FormationLine.Member> { new(1, 1), new(2, 1), new(3, 1) };
        var follow = FormationLine.Followers(squad, new HashSet<int> { 2, 3 });
        Assert.Equal(new[] { 2, 3 }, follow.Select(m => m.Id).ToArray());
    }

    [Fact]
    public void SplitEvenly_BalancesCountsAcrossLines() {
        var members = Enumerable.Range(1, 10).Select(id => new FormationLine.Member(id, 11 - id)).ToList();
        var two = FormationLine.SplitEvenly(members, 2);
        Assert.Equal(2, two.Length);
        Assert.Equal(5, two[0].Count);
        Assert.Equal(5, two[1].Count);
        var three = FormationLine.SplitEvenly(members, 3);
        Assert.Equal(4, three[0].Count);
        Assert.Equal(3, three[1].Count);
        Assert.Equal(3, three[2].Count);
        Assert.Equal(10, three.Sum(g => g.Count));
    }

    [Fact]
    public void Ghosts_LastTenSeconds() {
        Assert.Equal(10f, FormationLine.GhostSeconds);
    }

    [Fact]
    public void Paint_IncludesLiveTipWhilePaused() {
        var poly = new List<FormationLine.Point> { new(0, 0), new(200, 0) };
        var paint = FormationLine.Paint(poly, 800, 40);
        Assert.True(paint[^1].X > 200);
    }

    [Fact]
    public void CapOldest_KeepsTheNewestStrokes() {
        var items = Enumerable.Range(0, 60).ToList();
        FormationLine.CapOldest(items, FormationLine.MaxStrokes);
        Assert.Equal(FormationLine.MaxStrokes, items.Count);
        Assert.Equal(10, items[0]);
        Assert.Equal(59, items[^1]);
    }
}
