using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class UnitStoreScaleTests : IDisposable {
    public UnitStoreScaleTests() {
        UnitCaps.Reset();
    }

    public void Dispose() {
        UnitCaps.Reset();
    }
    [Fact]
    public void Kill_IsSwapRemove_AndGetMissesDead() {
        var pack = new DataLoader().Load(TestPaths.ContentRoot);
        var store = new UnitStore();
        store.Bind(pack.Registry);
        store.EnsureCapacity(8);
        var a = store.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(1, 1), 400);
        var b = store.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(2, 1), 400);
        var c = store.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(3, 1), 400);
        Assert.Equal(3, store.Alive.Count);
        Assert.True(a.CollisionRadius > 0);
        Assert.False(a.CanHarvest);
        store.Kill(b);
        Assert.Equal(2, store.Alive.Count);
        Assert.Null(store.Get(b.Id));
        Assert.False(b.Alive);
        Assert.NotNull(store.Get(a.Id));
        Assert.NotNull(store.Get(c.Id));
        Assert.Equal(0, store.Alive[0].StoreIndex);
        Assert.Equal(1, store.Alive[1].StoreIndex);
    }

    [Fact]
    public void CollectActive_SkipsIdle() {
        var store = new UnitStore();
        var idle = store.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(1, 1), 400);
        var move = store.Create(0, "naaf_sentinel_tank", FixedVector2.FromTile(2, 1), 400);
        move.Order = UnitOrder.Move;
        idle.Order = UnitOrder.Idle;
        var dest = new List<UnitState>();
        store.CollectActive(dest);
        Assert.Single(dest);
        Assert.Same(move, dest[0]);
    }

    [Fact]
    public void Caps_AreEightThousandPlayableAndTenThousandHard() {
        Assert.Equal(8_000, UnitStore.PlayableCap);
        Assert.Equal(10_000, UnitStore.HardCap);
        Assert.Equal(1_000, UnitCaps.PerPlayerAtPlayable);
        Assert.True(UnitCaps.EnforceHard);
    }

    [Fact]
    public void TryCreate_StopsAtHardCap() {
        var store = new UnitStore();
        for (var i = 0; i < UnitStore.HardCap; i++) {
            Assert.NotNull(store.TryCreate(0, "naaf_sentinel_tank", default, 1));
        }

        Assert.True(store.AtHardCap);
        Assert.Equal(0, store.SlotsLeft);
        Assert.Equal(UnitStore.HardCap, store.Alive.Count);
        Assert.Null(store.TryCreate(0, "naaf_sentinel_tank", default, 1));
        Assert.Throws<InvalidOperationException>(() => store.Create(0, "naaf_sentinel_tank", default, 1));
    }

    [Fact]
    public void TryCreate_WhenLimitOff_AllowsPastHardCap() {
        UnitCaps.EnforceHard = false;
        var store = new UnitStore();
        for (var i = 0; i < UnitStore.HardCap; i++) {
            Assert.NotNull(store.TryCreate(0, "naaf_sentinel_tank", default, 1));
        }

        Assert.False(store.AtHardCap);
        Assert.NotNull(store.TryCreate(0, "naaf_sentinel_tank", default, 1));
        Assert.Equal(UnitStore.HardCap + 1, store.Alive.Count);
    }
}
