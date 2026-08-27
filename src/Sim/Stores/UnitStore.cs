using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Stores;

/*
 * File: src/Sim/Stores/UnitStore.cs
 *
 * Alive unit list + id lookup. Sequential ids. Scan-based queries for the skeletal scale.
 */

public enum UnitOrder {
    Idle,
    Move,
    Attack,
    AttackMove,
    ForceAttack,
    Harvest,
    ReturnOre
}

/// <summary>Mutable runtime state for one unit.</summary>
public sealed class UnitState {
    public EntityId Id;
    public int PlayerId;
    public required string DefId;
    public FixedVector2 Position;
    public int Hp;
    public UnitOrder Order;
    public EntityId Target;
    public FixedVector2 Goal;
    public int Cooldown;
    public int Cargo;
    public string CargoKind = "ore";
    public List<FixedVector2> Path = [];
    public List<int> RegionPath = [];
    public int PathIndex;
    public FixedVector2 FormationOffset;
    public FixedVector2 NavAnchor;
    public bool Peeling;
    public int Facing;
    public int FireFlash;
    public bool Moving;
    public bool Alive = true;
    public int Xp;
    public int StuckTicks;
    /// <summary>Ticks near the stand tile without beating the closest approach.</summary>
    public int NoProgressTicks;
    /// <summary>Best squared distance to <see cref="Goal"/> this order; <see cref="long.MaxValue"/> until near.</summary>
    public long ClosestGoalSq = long.MaxValue;
    public int LastStepX;
    public int LastStepY;
    /// <summary>Consecutive move steps that reversed heading. Cleared by a forward step or a new order.</summary>
    public int ReverseTicks;
    /// <summary>Wrecked trucks burn for this many ticks, then despawn. Skipped by combat and movement.</summary>
    public int WreckTicks;
    /// <summary>Last tile that already stamped permanent fog. <see cref="int.MinValue"/> until the first reveal.</summary>
    public int FogTileX = int.MinValue;
    public int FogTileY = int.MinValue;
}

/// <summary>Data-oriented-ish unit storage (list + dictionary).</summary>
public sealed class UnitStore {
    private readonly Dictionary<int, UnitState> _byId = new();
    private readonly List<UnitState> _alive = [];
    private int _nextId = 1;

    public IReadOnlyList<UnitState> Alive => _alive;

    public void EnsureCapacity(int additional) {
        var need = _alive.Count + Math.Max(0, additional);
        if (_alive.Capacity < need) {
            _alive.Capacity = need;
        }
    }

    public UnitState Create(int playerId, string defId, FixedVector2 position, int hp) {
        var unit = new UnitState {
            Id = new EntityId(_nextId++),
            PlayerId = playerId,
            DefId = defId,
            Position = position,
            Hp = hp
        };
        _byId[unit.Id.Value] = unit;
        _alive.Add(unit);
        return unit;
    }

    public UnitState? Get(EntityId id) {
        return id.IsNone ? null : _byId.GetValueOrDefault(id.Value);
    }

    public void Kill(UnitState unit) {
        unit.Alive = false;
        _alive.Remove(unit);
    }

    public int CountFor(int playerId) {
        var n = 0;
        foreach (var unit in _alive) {
            if (unit.PlayerId == playerId) {
                n++;
            }
        }

        return n;
    }
}
