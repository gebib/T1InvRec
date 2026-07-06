using T1InvRec.Data.Definitions;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Combat;

/// <summary>Player-aimed superweapon blast. Buildings with IsSuperweapon do not auto-turret.</summary>
public static class SuperweaponSystem {
    public static int RadiusTiles(WeaponDef weapon) {
        return weapon.RadiusTiles > 0 ? weapon.RadiusTiles : Math.Max(3, weapon.RangeTiles / 4);
    }

    public static void TickCharge(DefinitionRegistry data, BuildingStore buildings) {
        foreach (var building in buildings.Alive) {
            if (!building.Alive || !building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (!def.IsSuperweapon) {
                continue;
            }

            if (building.Cooldown > 0) {
                building.Cooldown--;
            }
        }
    }

    public static void Arm(DefinitionRegistry data, BuildingState building) {
        var def = data.Building(building.DefId);
        if (!def.IsSuperweapon) {
            return;
        }

        var weapon = data.Weapon(def.WeaponId);
        building.Cooldown = weapon?.CooldownTicks ?? 600;
    }

    public static bool TryFire(
        DefinitionRegistry data,
        BuildingStore buildings,
        UnitStore units,
        BridgeStore bridges,
        PathGrid grid,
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

        var origin = CombatSystem.BuildingCenter(building);
        var dest = command.Destination;
        var range = weapon.RangeTiles * FixedVector2.UnitsPerTile;
        if ((dest - origin).LengthSquared > (long)range * range) {
            return false;
        }

        building.Cooldown = weapon.CooldownTicks;
        var radius = RadiusTiles(weapon);
        var radiusWorld = radius * FixedVector2.UnitsPerTile;
        var radiusSq = (long)radiusWorld * radiusWorld;
        worldEvents.Add(("sw_fire", dest, command.PlayerId));
        worldEvents.Add(("explode", dest, command.PlayerId));

        foreach (var unit in units.Alive.ToArray()) {
            if (!unit.Alive || unit.WreckTicks > 0) {
                continue;
            }

            if ((unit.Position - dest).LengthSquared > radiusSq) {
                continue;
            }

            unit.Hp -= weapon.Damage;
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

            other.Hp -= weapon.Damage;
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

                bridges.ApplyDamage(grid, tx + dx, ty + dy, weapon.Damage);
            }
        }

        return true;
    }
}
