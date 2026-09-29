using T1InvRec.Data.Definitions;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.World;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Combat;

/*
 * File: src/Sim/Combat/CombatSystem.cs
 *
 * Auto-acquires hostiles in range and applies weapon damage on cooldown.
 * ForceAttack keeps firing at a ground point until a new order.
 * - Emits WorldEvent via callback for 3D audio (shot/death) without referencing Audio.
 */

/// <summary>Combat event for presentation (audio/VFX).</summary>
public readonly struct CombatEvent {
    public CombatEvent(string kind, FixedVector2 position, int playerId) {
        Kind = kind;
        Position = position;
        PlayerId = playerId;
    }

    public string Kind { get; }
    public FixedVector2 Position { get; }
    public int PlayerId { get; }
}

/// <summary>Resolves targeting and damage.</summary>
public sealed class CombatSystem {
    public List<CombatEvent> Events { get; } = [];
    public Func<int, int, bool>? IsAllied { get; set; }

    public Action<UnitState>? BeforeUnitKilled { get; set; }

    /// <summary>When true, unit and turret weapons do not wait between shots.</summary>
    public bool DisableCooldowns { get; set; }

    /// <summary>True when this tick destroyed a bridge (nav must rebuild).</summary>
    public bool GeometryDirty { get; private set; }

    private readonly List<UnitState>[] _unitsByPlayer = CreatePlayerLists<UnitState>();
    private readonly List<BuildingState>[] _buildingsByPlayer = CreatePlayerLists<BuildingState>();
    private readonly UnitState _turretDummy = new() { DefId = "", Alive = true };
    private UnitState[] _unitBuf = new UnitState[64];
    private BuildingState[] _buildingBuf = new BuildingState[16];
    private int _unitBufN;
    private int _buildingBufN;

    private static List<T>[] CreatePlayerLists<T>() {
        var lists = new List<T>[8];
        for (var i = 0; i < 8; i++) {
            lists[i] = new List<T>(32);
        }

        return lists;
    }

    public void Tick(
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        DeterministicRng rng,
        BridgeStore? bridges = null,
        PathGrid? pathGrid = null,
        SpatialGrid? space = null,
        int tick = 0) {
        Events.Clear();
        GeometryDirty = false;
        CaptureAlive(units, buildings);
        for (var i = 0; i < _unitBufN; i++) {
            var unit = _unitBuf[i];
            if (!unit.Alive || unit.WreckTicks > 0) {
                continue;
            }

            if (unit.FireFlash > 0) {
                unit.FireFlash--;
            }

            var weapon = data.Weapon(unit.WeaponId);
            if (weapon is null) {
                continue;
            }

            if (DisableCooldowns) {
                unit.Cooldown = 0;
            } else if (unit.Cooldown > 0) {
                unit.Cooldown--;
            }

            if (unit.Order is UnitOrder.Move or UnitOrder.Harvest or UnitOrder.ReturnOre) {
                continue;
            }

            if (unit.Order == UnitOrder.ForceAttack) {
                TickForceAttack(units, buildings, bridges, pathGrid, rng, unit, weapon);
                continue;
            }

            var targetUnit = units.Get(unit.Target);
            var targetBuilding = buildings.Get(unit.Target);
            if (targetUnit is not { Alive: true } && targetBuilding is not { Alive: true }) {
                if (!TickBucket.Due(tick, unit.Id.Value, TickBucket.CombatAcquireStride)) {
                    continue;
                }

                unit.Target = Acquire(units, buildings, unit, weapon.RangeTiles, space);
                targetUnit = units.Get(unit.Target);
                targetBuilding = buildings.Get(unit.Target);
                if (!unit.Target.IsNone && unit.Cooldown <= 0) {
                    var aim = targetUnit?.Position ?? BuildingCenter(targetBuilding!);
                    Face(unit, aim);
                    unit.Cooldown = NextFireCooldown(weapon.CooldownTicks, rng);
                    continue;
                }
            }

            if (unit.Target.IsNone) {
                continue;
            }

            var targetPos = targetUnit?.Position ?? BuildingCenter(targetBuilding!);
            Face(unit, targetPos);
            var range = weapon.RangeTiles * FixedVector2.UnitsPerTile;
            var delta = targetPos - unit.Position;
            if (delta.LengthSquared > (long)range * range) {
                if (unit.Order == UnitOrder.Idle) {
                    unit.Order = UnitOrder.AttackMove;
                }

                continue;
            }

            if (unit.Cooldown > 0) {
                continue;
            }

            unit.Cooldown = NextFireCooldown(weapon.CooldownTicks, rng);
            unit.FireFlash = 3;
            Events.Add(new CombatEvent(ShotKind(weapon.ProjectileFamily), unit.Position, unit.PlayerId));

            if (targetUnit is { Alive: true }) {
                targetUnit.Hp -= weapon.Damage;
                if (targetUnit.Hp <= 0) {
                    ResolveUnitDeath(units, targetUnit);
                    unit.Xp += VeterancySystem.KillXp;
                    unit.Target = EntityId.None;
                }
            } else if (targetBuilding is { Alive: true }) {
                targetBuilding.Hp -= weapon.Damage;
                if (targetBuilding.Hp <= 0) {
                    Events.Add(new CombatEvent("explode", BuildingCenter(targetBuilding), targetBuilding.PlayerId));
                    buildings.Kill(targetBuilding);
                    unit.Xp += VeterancySystem.StructureXp;
                    unit.Target = EntityId.None;
                }
            }
        }

        TickTurrets(data, units, buildings, rng, space);
    }

    private void CaptureAlive(UnitStore units, BuildingStore buildings) {
        for (var p = 0; p < 8; p++) {
            _unitsByPlayer[p].Clear();
            _buildingsByPlayer[p].Clear();
        }

        var alive = units.Alive;
        var n = alive.Count;
        if (_unitBuf.Length < n) {
            Array.Resize(ref _unitBuf, n);
        }

        _unitBufN = n;
        for (var i = 0; i < n; i++) {
            var unit = alive[i];
            _unitBuf[i] = unit;
            if (unit.Alive && unit.WreckTicks <= 0 && (uint)unit.PlayerId < 8) {
                _unitsByPlayer[unit.PlayerId].Add(unit);
            }
        }

        var built = buildings.Alive;
        var bn = built.Count;
        if (_buildingBuf.Length < bn) {
            Array.Resize(ref _buildingBuf, bn);
        }

        _buildingBufN = bn;
        for (var i = 0; i < bn; i++) {
            var building = built[i];
            _buildingBuf[i] = building;
            if (building.Alive && (uint)building.PlayerId < 8) {
                _buildingsByPlayer[building.PlayerId].Add(building);
            }
        }
    }

    private int HostileUnitCount(int playerId) {
        var n = 0;
        for (var p = 0; p < 8; p++) {
            if (p == playerId || Allied(playerId, p)) {
                continue;
            }

            n += _unitsByPlayer[p].Count;
        }

        return n;
    }

    private EntityId Acquire(
        UnitStore units,
        BuildingStore buildings,
        UnitState self,
        int rangeTiles,
        SpatialGrid? space) {
        var range = rangeTiles * FixedVector2.UnitsPerTile;
        var rangeSq = (long)range * range;
        EntityId best = EntityId.None;
        long bestD = long.MaxValue;

        var hostileN = HostileUnitCount(self.PlayerId);
        if (hostileN > 0) {
            if (hostileN > 48 && space is not null && space.Count > 0) {
                var hit = space.FindNearest(
                    self.Position.X,
                    self.Position.Y,
                    range,
                    other => other.Alive
                        && other.WreckTicks <= 0
                        && other.Id.Value != self.Id.Value
                        && other.PlayerId != self.PlayerId
                        && !Allied(self.PlayerId, other.PlayerId));
                if (hit is not null) {
                    return hit.Id;
                }
            } else {
                for (var p = 0; p < 8; p++) {
                    if (p == self.PlayerId || Allied(self.PlayerId, p)) {
                        continue;
                    }

                    var foes = _unitsByPlayer[p];
                    for (var i = 0; i < foes.Count; i++) {
                        var other = foes[i];
                        if (!other.Alive || other.WreckTicks > 0) {
                            continue;
                        }

                        var d = (other.Position - self.Position).LengthSquared;
                        if (d <= rangeSq && d < bestD) {
                            bestD = d;
                            best = other.Id;
                        }
                    }
                }

                if (!best.IsNone) {
                    return best;
                }
            }
        }

        for (var p = 0; p < 8; p++) {
            if (p == self.PlayerId || Allied(self.PlayerId, p)) {
                continue;
            }

            var structures = _buildingsByPlayer[p];
            for (var i = 0; i < structures.Count; i++) {
                var building = structures[i];
                if (!building.Alive) {
                    continue;
                }

                var pos = BuildingCenter(building);
                var d = (pos - self.Position).LengthSquared;
                if (d <= rangeSq && d < bestD) {
                    bestD = d;
                    best = building.Id;
                }
            }
        }

        return best;
    }

    private void TickForceAttack(
        UnitStore units,
        BuildingStore buildings,
        BridgeStore? bridges,
        PathGrid? pathGrid,
        DeterministicRng rng,
        UnitState unit,
        WeaponDef weapon) {
        Face(unit, unit.Goal);
        if (!InWeaponRange(unit, weapon, unit.Goal)) {
            return;
        }

        if (unit.Cooldown > 0) {
            return;
        }

        unit.Cooldown = NextFireCooldown(weapon.CooldownTicks, rng);
        unit.FireFlash = 3;
        Events.Add(new CombatEvent(ShotKind(weapon.ProjectileFamily), unit.Position, unit.PlayerId));
        StrikePoint(units, buildings, bridges, pathGrid, unit, unit.Goal, weapon);
    }

    /// <summary>True when <paramref name="aim"/> is inside the weapon's circular range.</summary>
    public static bool InWeaponRange(UnitState unit, WeaponDef weapon, FixedVector2 aim) {
        var range = weapon.RangeTiles * FixedVector2.UnitsPerTile;
        return (aim - unit.Position).LengthSquared <= (long)range * range;
    }

    private void StrikePoint(
        UnitStore units,
        BuildingStore buildings,
        BridgeStore? bridges,
        PathGrid? pathGrid,
        UnitState shooter,
        FixedVector2 aim,
        WeaponDef weapon) {
        var blast = BlastRadius(weapon);
        var blastSq = (long)blast * blast;
        for (var i = 0; i < _unitBufN; i++) {
            var other = _unitBuf[i];
            if (!other.Alive || other.WreckTicks > 0 || other.Id.Value == shooter.Id.Value) {
                continue;
            }

            if ((other.Position - aim).LengthSquared > blastSq) {
                continue;
            }

            other.Hp -= weapon.Damage;
            if (other.Hp <= 0) {
                ResolveUnitDeath(units, other);
                shooter.Xp += VeterancySystem.KillXp;
            }
        }

        for (var i = 0; i < _buildingBufN; i++) {
            var building = _buildingBuf[i];
            if (!building.Alive) {
                continue;
            }

            var center = BuildingCenter(building);
            var onFootprint = BuildingFootprint.Contains(
                building.TileX, building.TileY, building.FootprintW, building.FootprintH, aim.TileX, aim.TileY);
            if (!onFootprint && (center - aim).LengthSquared > blastSq) {
                continue;
            }

            building.Hp -= weapon.Damage;
            if (building.Hp <= 0) {
                Events.Add(new CombatEvent("explode", center, building.PlayerId));
                buildings.Kill(building);
                shooter.Xp += VeterancySystem.StructureXp;
            }
        }

        if (bridges is not null && pathGrid is not null) {
            var before = bridges.At(aim.TileX, aim.TileY);
            if (before is { Intact: true }) {
                bridges.ApplyDamage(pathGrid, aim.TileX, aim.TileY, weapon.Damage);
                if (!before.Intact) {
                    GeometryDirty = true;
                    Events.Add(new CombatEvent("explode", aim, shooter.PlayerId));
                }
            }
        }
    }

    private static int BlastRadius(WeaponDef weapon) {
        var tiles = weapon.RadiusTiles > 0 ? weapon.RadiusTiles : 1;
        return tiles * WorldMetrics.UnitsPerTile / 2;
    }

    private static void Face(UnitState unit, FixedVector2 target) {
        unit.Facing = UnitFacing.FromDelta(target.X - unit.Position.X, target.Y - unit.Position.Y);
    }

    private bool Allied(int a, int b) => IsAllied?.Invoke(a, b) == true;

    private void TickTurrets(
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        DeterministicRng rng,
        SpatialGrid? space) {
        for (var i = 0; i < _buildingBufN; i++) {
            var building = _buildingBuf[i];
            if (!building.Alive || !building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (def.IsSuperweapon) {
                continue;
            }

            var weapon = data.Weapon(def.WeaponId);
            if (weapon is null) {
                continue;
            }

            if (DisableCooldowns) {
                building.Cooldown = 0;
            } else if (building.Cooldown > 0) {
                building.Cooldown--;
                continue;
            }

            var origin = BuildingCenter(building);
            _turretDummy.Id = building.Id;
            _turretDummy.PlayerId = building.PlayerId;
            _turretDummy.DefId = building.DefId;
            _turretDummy.Position = origin;
            var target = Acquire(units, buildings, _turretDummy, weapon.RangeTiles, space);
            if (target.IsNone) {
                continue;
            }

            building.Cooldown = NextFireCooldown(weapon.CooldownTicks, rng);
            Events.Add(new CombatEvent(ShotKind(weapon.ProjectileFamily), origin, building.PlayerId));
            var targetUnit = units.Get(target);
            var targetBuilding = buildings.Get(target);
            if (targetUnit is { Alive: true }) {
                targetUnit.Hp -= weapon.Damage;
                if (targetUnit.Hp <= 0) {
                    ResolveUnitDeath(units, targetUnit);
                }
            } else if (targetBuilding is { Alive: true }) {
                targetBuilding.Hp -= weapon.Damage;
                if (targetBuilding.Hp <= 0) {
                    Events.Add(new CombatEvent("explode", BuildingCenter(targetBuilding), targetBuilding.PlayerId));
                    buildings.Kill(targetBuilding);
                }
            }
        }
    }

    private int NextFireCooldown(int baseTicks, DeterministicRng rng) {
        return DisableCooldowns ? 0 : RollFireCooldown(baseTicks, rng);
    }

    /// <summary>
    ///     Next shot wait in ticks: base cooldown plus a deterministic stagger so a squad does not fire in lockstep.
    /// </summary>
    public static int RollFireCooldown(int baseTicks, DeterministicRng rng) {
        var baseWait = Math.Max(1, baseTicks);
        var spread = Math.Max(1, (baseWait + 2) / 3);
        return Math.Max(1, baseWait - spread + rng.Next(spread * 2 + 1));
    }

    private static string ShotKind(string projectileFamily) {
        return projectileFamily switch {
            "cannon" => "shot_cannon",
            "beam" => "shot_beam",
            "missile" => "shot_missile",
            _ => "shot_smallarms"
        };
    }

    public static FixedVector2 BuildingCenter(BuildingState building) {
        return new FixedVector2(
            BuildingFootprint.WorldX(building.TileX, building.FootprintW),
            BuildingFootprint.WorldY(building.TileY, building.FootprintH));
    }

    private void ResolveUnitDeath(UnitStore units, UnitState target) {
        BeforeUnitKilled?.Invoke(target);
        if (target.WreckTicks > 0) {
            Events.Add(new CombatEvent("burn", target.Position, target.PlayerId));
            return;
        }

        Events.Add(new CombatEvent("explode", target.Position, target.PlayerId));
        units.Kill(target);
    }
}
