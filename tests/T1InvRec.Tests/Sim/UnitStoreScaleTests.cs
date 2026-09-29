using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Tests.Sim;

public sealed class UnitStoreScaleTests {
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
}
