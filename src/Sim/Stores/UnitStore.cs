using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Stores;

/*
 * File: src/Sim/Stores/UnitStore.cs
 *
 * Contiguous alive list + id map. Kill is swap-remove (O(1)). Hot def stats
 * are copied onto the unit at spawn so tick loops do not dictionary-lookup
 * DefId. Capacity is reserved for the 10k hard cap (ADR 0004) so the list
 * does not grow during a match.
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

    /// <summary>Index in <see cref="UnitStore"/> alive list. Swap-remove updates this.</summary>
    public int StoreIndex = -1;

    public int CollisionRadius = CollisionBody.InfantryRadius;
    public int MoveSpeed = 192;
    public int MaxHp;
    public int VisionTiles = 1;
    public int CargoCapacity;
    public bool CanHarvest;
    public bool IsNaval;
    public bool IsEngineer;
    public bool CanDeploy;
    public bool CanCarryContainer;
    public string WeaponId = "";

    public void BindDef(T1InvRec.Data.Definitions.UnitDef def) {
        DefId = string.IsInterned(def.Id) ?? string.Intern(def.Id);
        CollisionRadius = def.CollisionRadiusUnits;
        MoveSpeed = def.MoveSpeed;
        MaxHp = def.MaxHp;
        VisionTiles = def.VisionTiles;
        CargoCapacity = def.CargoCapacity;
        CanHarvest = def.CanHarvest;
        IsNaval = def.IsNaval;
        IsEngineer = def.IsEngineer;
        CanDeploy = def.CanDeploy;
        CanCarryContainer = def.CanCarryContainer;
        WeaponId = def.WeaponId.Length == 0 ? "" : string.IsInterned(def.WeaponId) ?? string.Intern(def.WeaponId);
    }
}

/// <summary>Swap-remove unit store. Playable target 8k @ 60 FPS; hard cap 10k (ADR 0004).</summary>
public sealed class UnitStore {
    public const int PlayableCap = UnitCaps.Playable;
    public const int HardCap = UnitCaps.Hard;
    public const int DefaultCapacity = HardCap;

    private readonly Dictionary<int, UnitState> _byId = new(DefaultCapacity);
    private readonly List<UnitState> _alive = new(DefaultCapacity);
    private DefinitionRegistry? _data;
    private int _nextId = 1;

    public IReadOnlyList<UnitState> Alive => _alive;

    public void Bind(DefinitionRegistry data) {
        _data = data;
    }

    public void EnsureCapacity(int additional) {
        var need = _alive.Count + Math.Max(0, additional);
        if (UnitCaps.EnforceHard) {
            need = Math.Min(HardCap, need);
        }

        if (_alive.Capacity < need) {
            _alive.Capacity = need;
        }
    }

    public bool AtHardCap => UnitCaps.EnforceHard && _alive.Count >= HardCap;

    public int SlotsLeft => UnitCaps.EnforceHard
        ? Math.Max(0, HardCap - _alive.Count)
        : int.MaxValue - _alive.Count;

    public UnitState Create(int playerId, string defId, FixedVector2 position, int hp) {
        return TryCreate(playerId, defId, position, hp)
            ?? throw new InvalidOperationException("Unit hard cap is " + HardCap + " (ADR 0004).");
    }

    public UnitState? TryCreate(int playerId, string defId, FixedVector2 position, int hp) {
        if (AtHardCap) {
            return null;
        }

        var interned = string.IsInterned(defId) ?? string.Intern(defId);
        var unit = new UnitState {
            Id = new EntityId(_nextId++),
            PlayerId = playerId,
            DefId = interned,
            Position = position,
            Hp = hp,
            MaxHp = hp,
            Path = new List<FixedVector2>(8),
            RegionPath = new List<int>(8)
        };
        if (_data is not null && _data.TryGetUnit(interned, out var def)) {
            unit.BindDef(def);
            unit.Hp = hp;
        }

        unit.StoreIndex = _alive.Count;
        _byId[unit.Id.Value] = unit;
        _alive.Add(unit);
        return unit;
    }

    public UnitState? Get(EntityId id) {
        return id.IsNone ? null : _byId.GetValueOrDefault(id.Value);
    }

    public void Kill(UnitState unit) {
        if (!unit.Alive) {
            return;
        }

        unit.Alive = false;
        _byId.Remove(unit.Id.Value);
        var i = unit.StoreIndex;
        var last = _alive.Count - 1;
        if ((uint)i < (uint)_alive.Count && _alive[i] == unit) {
            if (i != last) {
                var moved = _alive[last];
                _alive[i] = moved;
                moved.StoreIndex = i;
            }

            _alive.RemoveAt(last);
        } else {
            _alive.Remove(unit);
            for (var n = 0; n < _alive.Count; n++) {
                _alive[n].StoreIndex = n;
            }
        }

        unit.StoreIndex = -1;
    }

    /// <summary>Units that must run steer / harvest this tick (not idle wrecks).</summary>
    public void CollectActive(List<UnitState> dest) {
        dest.Clear();
        var alive = _alive;
        var n = alive.Count;
        if (dest.Capacity < n) {
            dest.Capacity = n;
        }

        for (var i = 0; i < n; i++) {
            var unit = alive[i];
            if (unit.WreckTicks > 0 || unit.Order == UnitOrder.Idle) {
                continue;
            }

            dest.Add(unit);
        }
    }

    public int CountFor(int playerId) {
        var n = 0;
        var alive = _alive;
        for (var i = 0; i < alive.Count; i++) {
            if (alive[i].PlayerId == playerId) {
                n++;
            }
        }

        return n;
    }
}
