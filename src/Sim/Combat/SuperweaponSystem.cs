using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Combat;

/// <summary>
///     Player-aimed superweapons. Buildings with IsSuperweapon do not auto-turret.
///     Charge pauses under low power. Only Tempest goes critical if left ready:
///     it keeps the dust devil on itself and lashes the area around it instead of firing wild.
///     Other superweapons stay ready until the player fires them.
/// </summary>
public static class SuperweaponSystem {
    public const int OverloadStartTicks = 300;
    public const int OverloadAlarmPeriodTicks = 20;
    public const int OverloadFieldMinRadiusTiles = 5;
    public const int OverloadFieldMaxRadiusTiles = 14;
    public const int OverloadShakeRadiusTiles = 16;
    public const int MaxClocks = 8;

    public static int RadiusTiles(WeaponDef weapon) {
        return weapon.RadiusTiles > 0 ? weapon.RadiusTiles : Math.Max(3, weapon.RangeTiles / 4);
    }

    public static int ChargeMax(DefinitionRegistry data, string defId) {
        var def = data.Building(defId);
        if (!def.IsSuperweapon) {
            return 1;
        }

        var weapon = data.Weapon(def.WeaponId);
        return Math.Max(1, weapon?.CooldownTicks ?? 600);
    }

    public static float ChargeProgress(DefinitionRegistry data, BuildingState building) {
        if (building.Cooldown <= 0) {
            return 1f;
        }

        var max = ChargeMax(data, building.DefId);
        return Math.Clamp(1f - building.Cooldown / (float)max, 0f, 1f);
    }

    public static bool OverloadsWhenHeld(string defId) {
        return SwKind(defId) == "tempest";
    }

    /// <summary>
    ///     One of each superweapon def per player: queued, constructing, or standing.
    ///     Destroying that building frees the slot.
    /// </summary>
    public static bool PlayerHolds(string defId, int playerId, BuildingStore buildings, int queued) {
        if (queued > 0) {
            return true;
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId && string.Equals(building.DefId, defId, StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    public static void TickCharge(
        DefinitionRegistry data,
        BuildingStore buildings,
        PowerSystem power,
        List<(string Kind, FixedVector2 Position, int PlayerId)>? worldEvents = null,
        bool disableCooldowns = false) {
        foreach (var building in buildings.Alive) {
            if (!building.Alive || !building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (!def.IsSuperweapon) {
                continue;
            }

            if (power.LowPower(building.PlayerId)) {
                continue;
            }

            if (disableCooldowns) {
                building.Cooldown = 0;
            } else if (building.Cooldown > 0) {
                building.Cooldown--;
                building.OverloadTicks = 0;
                continue;
            }

            if (building.Cooldown > 0) {
                building.OverloadTicks = 0;
                continue;
            }

            if (!OverloadsWhenHeld(building.DefId)) {
                building.OverloadTicks = 0;
                continue;
            }

            building.OverloadTicks++;
            if (building.OverloadTicks < OverloadStartTicks) {
                continue;
            }

            if (worldEvents is not null && (building.OverloadTicks - OverloadStartTicks) % OverloadAlarmPeriodTicks == 0) {
                worldEvents.Add(("sw_tempest_alarm", CombatSystem.BuildingCenter(building), building.PlayerId));
            }
        }
    }

    public static void TickWorld(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        DeterministicRng rng,
        int mapW,
        int mapH,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled) {
        TickBolts(data, buildings, units, bridges, grid, world, worldEvents, beforeUnitKilled);
        TickDelays(data, buildings, units, bridges, grid, world, rng, mapW, mapH, worldEvents, beforeUnitKilled);
        TickOverloadField(buildings, units, bridges, grid, world, worldEvents, beforeUnitKilled);
    }

    public static void Arm(DefinitionRegistry data, BuildingState building) {
        var def = data.Building(building.DefId);
        if (!def.IsSuperweapon) {
            return;
        }

        var weapon = data.Weapon(def.WeaponId);
        building.Cooldown = weapon?.CooldownTicks ?? 600;
        building.OverloadTicks = 0;
    }

    public static bool TryFire(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        GameCommand command,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled) {
        var building = buildings.Get(command.Source);
        if (building is null || building.PlayerId != command.PlayerId || !building.IsComplete) {
            return false;
        }

        var def = data.Building(building.DefId);
        if (!def.IsSuperweapon) {
            return false;
        }

        var weapon = data.Weapon(def.WeaponId);
        if (weapon is null || building.Cooldown > 0) {
            return false;
        }

        Launch(data, building, weapon, command.Destination, world, worldEvents, aimed: true);
        return true;
    }

    public static int OverloadHeldTicks(int overloadTicks) {
        return Math.Max(0, overloadTicks - OverloadStartTicks);
    }

    public static int OverloadFieldRadiusTiles(int overloadTicks) {
        var held = OverloadHeldTicks(overloadTicks);
        return Math.Clamp(OverloadFieldMinRadiusTiles + held / 40, OverloadFieldMinRadiusTiles, OverloadFieldMaxRadiusTiles);
    }

    public static int OverloadFieldDamage(int overloadTicks) {
        return 1 + OverloadHeldTicks(overloadTicks) / 50;
    }

    private static void TickOverloadField(
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled) {
        foreach (var building in buildings.Alive.ToArray()) {
            if (!building.Alive || !building.IsComplete || building.Cooldown > 0 || building.OverloadTicks < OverloadStartTicks) {
                continue;
            }

            if (!OverloadsWhenHeld(building.DefId)) {
                continue;
            }

            var origin = CombatSystem.BuildingCenter(building);
            var radius = OverloadFieldRadiusTiles(building.OverloadTicks);
            var held = OverloadHeldTicks(building.OverloadTicks);
            var radiusWorld = radius * FixedVector2.UnitsPerTile;
            var radiusSq = (long)radiusWorld * radiusWorld;
            var damage = OverloadFieldDamage(building.OverloadTicks);
            if (held % 2 == 0) {
                foreach (var unit in units.Alive.ToArray()) {
                    if (!unit.Alive || unit.WreckTicks > 0 || (unit.Position - origin).LengthSquared > radiusSq) {
                        continue;
                    }

                    unit.Hp -= damage;
                    if (unit.Hp <= 0) {
                        beforeUnitKilled?.Invoke(unit);
                        if (unit.WreckTicks > 0) {
                            worldEvents.Add(("burn", unit.Position, unit.PlayerId));
                            continue;
                        }

                        worldEvents.Add(("explode", unit.Position, unit.PlayerId));
                        units.Kill(unit);
                    }
                }

                foreach (var other in buildings.Alive.ToArray()) {
                    if (!other.Alive || other.Id.Value == building.Id.Value) {
                        continue;
                    }

                    var center = CombatSystem.BuildingCenter(other);
                    if ((center - origin).LengthSquared > radiusSq) {
                        continue;
                    }

                    other.Hp -= damage;
                    if (other.Hp <= 0) {
                        worldEvents.Add(("explode", center, other.PlayerId));
                        grid.SetBlocked(other.TileX, other.TileY, other.FootprintW, other.FootprintH, false);
                        buildings.Kill(other);
                    }
                }
            }

            if (held % 8 == 0) {
                var tx = building.TileX;
                var ty = building.TileY;
                for (var dy = -radius; dy <= radius; dy++) {
                    for (var dx = -radius; dx <= radius; dx++) {
                        if (dx * dx + dy * dy > radius * radius) {
                            continue;
                        }

                        var x = tx + dx;
                        var y = ty + dy;
                        bridges.ApplyDamage(grid, x, y, Math.Max(1, damage / 2));
                        if (grid.ClearTree(x, y)) {
                            world.ClearedTrees.Add((x, y));
                        }
                    }
                }

                worldEvents.Add(("sw_tempest_quake", origin, building.PlayerId));
            }
        }
    }

    private static void Launch(
        DefinitionRegistry data,
        BuildingState building,
        WeaponDef weapon,
        FixedVector2 dest,
        SuperweaponWorld world,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        bool aimed) {
        var origin = CombatSystem.BuildingCenter(building);
        var kind = SwKind(building.DefId);
        var radius = RadiusTiles(weapon);
        building.Cooldown = weapon.CooldownTicks;
        building.OverloadTicks = 0;
        worldEvents.Add(("sw_fire_" + kind, origin, building.PlayerId));

        if (kind is "gravity" or "horizon") {
            world.Delays.Add(new SwDelay {
                Kind = kind,
                PlayerId = building.PlayerId,
                Dest = dest,
                Radius = radius,
                Damage = weapon.Damage,
                TicksLeft = kind == "gravity" ? 100 : 20,
                Teleport = kind == "horizon"
            });
            worldEvents.Add(("sw_" + kind, dest, building.PlayerId));
            return;
        }

        if (kind == "tsar") {
            world.Bolts.Add(MakeBolt(kind, building, origin, dest, weapon, radius, carve: false, speed: FixedVector2.UnitsPerTile));
            return;
        }

        if (kind == "swarm") {
            for (var i = 0; i < 6; i++) {
                var jitter = new FixedVector2(
                    dest.X + (i - 3) * FixedVector2.UnitsPerTile / 2,
                    dest.Y + ((i & 1) == 0 ? 1 : -1) * FixedVector2.UnitsPerTile);
                world.Bolts.Add(MakeBolt(kind, building, origin, jitter, weapon, Math.Max(1, radius / 2), carve: true, speed: FixedVector2.UnitsPerTile * 2 / 3));
            }

            return;
        }

        if (kind == "tempest") {
            world.Bolts.Add(MakeBolt(kind, building, origin, dest, weapon, radius, carve: true, speed: FixedVector2.UnitsPerTile));
            return;
        }

        world.Bolts.Add(MakeBolt(kind, building, origin, dest, weapon, radius, carve: false, speed: int.MaxValue / 8));
        _ = aimed;
        _ = data;
    }

    private static SwBolt MakeBolt(
        string kind,
        BuildingState building,
        FixedVector2 origin,
        FixedVector2 dest,
        WeaponDef weapon,
        int radius,
        bool carve,
        int speed) {
        return new SwBolt {
            Kind = kind,
            PlayerId = building.PlayerId,
            SourceId = building.Id.Value,
            Position = origin,
            Dest = dest,
            Speed = Math.Max(FixedVector2.UnitsPerTile / 4, speed),
            Radius = radius,
            Damage = weapon.Damage,
            Size = kind == "tempest" ? 8 : 4,
            MaxSize = kind == "tempest" ? 28 : 12,
            CarvePath = carve
        };
    }

    private static void TickBolts(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled) {
        for (var i = world.Bolts.Count - 1; i >= 0; i--) {
            var bolt = world.Bolts[i];
            var delta = bolt.Dest - bolt.Position;
            var dist = FixedVector2.IntegerSqrt(delta.LengthSquared);
            var arrived = dist <= bolt.Speed || dist <= 0;
            if (!arrived) {
                bolt.Position = bolt.Position.MoveTowards(bolt.Dest, bolt.Speed);
            } else {
                bolt.Position = bolt.Dest;
            }

            if (bolt.Size < bolt.MaxSize) {
                bolt.Size++;
            }

            if (bolt.CarvePath) {
                Strike(data, buildings, units, bridges, grid, world, bolt, bolt.Position, bolt.Radius, worldEvents, beforeUnitKilled, splash: false);
            }

            if (!arrived) {
                continue;
            }

            Strike(data, buildings, units, bridges, grid, world, bolt, bolt.Dest, bolt.Radius, worldEvents, beforeUnitKilled, splash: true);
            worldEvents.Add(("sw_hit_" + bolt.Kind, bolt.Dest, bolt.PlayerId));
            worldEvents.Add(("explode", bolt.Dest, bolt.PlayerId));
            world.Bolts.RemoveAt(i);
        }
    }

    private static void TickDelays(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        DeterministicRng rng,
        int mapW,
        int mapH,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled) {
        for (var i = world.Delays.Count - 1; i >= 0; i--) {
            var delay = world.Delays[i];
            delay.TicksLeft--;
            if (delay.TicksLeft > 0) {
                continue;
            }

            if (delay.Teleport) {
                Teleport(units, grid, delay, rng, mapW, mapH, worldEvents);
            }

            var dummy = new SwBolt {
                Kind = delay.Kind,
                PlayerId = delay.PlayerId,
                Damage = delay.Damage,
                Radius = delay.Radius
            };
            Strike(data, buildings, units, bridges, grid, world, dummy, delay.Dest, delay.Radius, worldEvents, beforeUnitKilled, splash: true);
            worldEvents.Add(("sw_hit_" + delay.Kind, delay.Dest, delay.PlayerId));
            worldEvents.Add(("explode", delay.Dest, delay.PlayerId));
            world.Delays.RemoveAt(i);
        }
    }

    private static void Teleport(
        UnitStore units,
        PathGrid grid,
        SwDelay delay,
        DeterministicRng rng,
        int mapW,
        int mapH,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents) {
        var radiusWorld = delay.Radius * FixedVector2.UnitsPerTile;
        var radiusSq = (long)radiusWorld * radiusWorld;
        foreach (var unit in units.Alive) {
            if (!unit.Alive || unit.WreckTicks > 0 || (unit.Position - delay.Dest).LengthSquared > radiusSq) {
                continue;
            }

            var tx = rng.Next(Math.Max(1, mapW));
            var ty = rng.Next(Math.Max(1, mapH));
            if (grid.IsWater(tx, ty) || grid.IsWalkable(tx, ty)) {
                unit.Position = FixedVector2.FromTile(tx, ty);
                unit.Path.Clear();
                worldEvents.Add(("sw_horizon", unit.Position, unit.PlayerId));
            }
        }
    }

    private static void Strike(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
        SuperweaponWorld world,
        SwBolt bolt,
        FixedVector2 dest,
        int radius,
        List<(string Kind, FixedVector2 Position, int PlayerId)> worldEvents,
        Action<UnitState>? beforeUnitKilled,
        bool splash) {
        var radiusWorld = Math.Max(1, radius) * FixedVector2.UnitsPerTile;
        var radiusSq = (long)radiusWorld * radiusWorld;
        _ = data;

        foreach (var unit in units.Alive.ToArray()) {
            if (!unit.Alive || unit.WreckTicks > 0) {
                continue;
            }

            if ((unit.Position - dest).LengthSquared > radiusSq) {
                continue;
            }

            if (!splash && !bolt.Hit.Add(unit.Id.Value)) {
                continue;
            }

            unit.Hp -= bolt.Damage;
            if (unit.Hp <= 0) {
                beforeUnitKilled?.Invoke(unit);
                if (unit.WreckTicks > 0) {
                    worldEvents.Add(("burn", unit.Position, unit.PlayerId));
                    continue;
                }

                worldEvents.Add(("explode", unit.Position, unit.PlayerId));
                units.Kill(unit);
            }
        }

        foreach (var other in buildings.Alive.ToArray()) {
            if (!other.Alive) {
                continue;
            }

            var center = CombatSystem.BuildingCenter(other);
            if ((center - dest).LengthSquared > radiusSq) {
                continue;
            }

            if (!splash && !bolt.Hit.Add(other.Id.Value)) {
                continue;
            }

            other.Hp -= bolt.Damage;
            if (other.Hp <= 0) {
                worldEvents.Add(("explode", center, other.PlayerId));
                grid.SetBlocked(other.TileX, other.TileY, other.FootprintW, other.FootprintH, false);
                buildings.Kill(other);
            }
        }

        var tx = dest.TileX;
        var ty = dest.TileY;
        for (var dy = -radius; dy <= radius; dy++) {
            for (var dx = -radius; dx <= radius; dx++) {
                if (dx * dx + dy * dy > radius * radius) {
                    continue;
                }

                var x = tx + dx;
                var y = ty + dy;
                bridges.ApplyDamage(grid, x, y, bolt.Damage);
                if (grid.ClearTree(x, y)) {
                    world.ClearedTrees.Add((x, y));
                }
            }
        }
    }

    public static string SwKind(string defId) {
        if (defId.Contains("tempest", StringComparison.OrdinalIgnoreCase)) {
            return "tempest";
        }

        if (defId.Contains("tsar", StringComparison.OrdinalIgnoreCase)) {
            return "tsar";
        }

        if (defId.Contains("swarm", StringComparison.OrdinalIgnoreCase)) {
            return "swarm";
        }

        if (defId.Contains("gravity", StringComparison.OrdinalIgnoreCase)) {
            return "gravity";
        }

        if (defId.Contains("event_horizon", StringComparison.OrdinalIgnoreCase) || defId.Contains("horizon", StringComparison.OrdinalIgnoreCase)) {
            return "horizon";
        }

        return "antimatter";
    }
}
