using T1InvRec.Data.Definitions;
using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Data.Menus;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Pathfinding;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.AI;

/*
 * File: src/Sim/AI/AiSystem.cs
 *
 * Light skirmish opponent: same rules as a human. HQ queues the spine (power,
 * economy, barracks, factory), then trains from those buildings and spends the
 * match starting stocks. Difficulty is tempo and army cap — not free units.
 * Commands only — no teleport / HP edits / cheat spawns.
 */

/// <summary>Scripted command-source opponent. Difficulty changes tempo and army size.</summary>
public sealed class AiSystem {
    private readonly int[] _cooldown = new int[8];

    public void Tick(
        int playerId,
        int tick,
        AiDifficulty difficulty,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        var profile = Profile(difficulty);
        if (tick < profile.FirstActTick) {
            return;
        }

        var hq = buildings.FindHq(playerId);
        if (hq is null) {
            return;
        }

        var faction = data.Building(hq.DefId).Faction;
        // Finished HQ jobs still need a map click; don't leave them parked on cooldown.
        PlaceReady(playerId, tick, hq, data, buildings, queue, sim);
        if (_cooldown[playerId] > 0) {
            _cooldown[playerId]--;
            return;
        }

        _cooldown[playerId] = profile.Cooldown;
        Expand(playerId, tick, hq, faction, profile, data, buildings, economy, queue, sim);
        Train(playerId, tick, faction, profile, data, units, buildings, economy, queue, sim);
        Attack(playerId, tick, profile, data, units, buildings, queue, sim);
    }

    private static void PlaceReady(
        int playerId,
        int tick,
        BuildingState hq,
        DefinitionRegistry data,
        BuildingStore buildings,
        CommandQueue queue,
        Simulation sim) {
        var ready = sim.ReadyToPlace[playerId];
        if (ready is null || !data.HasBuilding(ready)) {
            return;
        }

        var def = data.Building(ready);
        var spot = PlacementRules.FindSpot(sim.PathGrid, buildings, sim.Units, sim.Economy, playerId, hq.TileX, hq.TileY, def.WidthTiles, def.HeightTiles);
        if (spot is null) {
            return;
        }

        queue.Enqueue(new GameCommand {
            Type = CommandType.PlaceBuilding,
            PlayerId = playerId,
            TargetTick = tick,
            Source = hq.Id,
            DefId = ready,
            Destination = FixedVector2.FromTile(spot.Value.X, spot.Value.Y)
        });
    }

    private static void Expand(
        int playerId,
        int tick,
        BuildingState hq,
        FactionId faction,
        AiProfile profile,
        DefinitionRegistry data,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        if (sim.ReadyToPlace[playerId] is not null || sim.Production.Busy(playerId)) {
            return;
        }

        foreach (var def in Spine(data, faction, profile.UseFactory)) {
            if (Owns(buildings, playerId, def.Id)) {
                continue;
            }

            if (!CanPay(economy, playerId, def.Cost, faction)) {
                return;
            }

            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = hq.Id,
                DefId = def.Id
            });
            return;
        }
    }

    private static void Train(
        int playerId,
        int tick,
        FactionId faction,
        AiProfile profile,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue,
        Simulation sim) {
        var army = units.Alive.Count(u => u.PlayerId == playerId && !data.Unit(u.DefId).CanHarvest);
        if (army >= profile.MaxArmy) {
            return;
        }

        var infantryDef = SkirmishKit.FirstOf(data, faction, "infantry");
        var tankDef = SkirmishKit.FirstOf(data, faction, "vehicle");
        var harvesterDef = SkirmishKit.FirstOf(data, faction, "harvester");
        var barracksDef = SkirmishKit.FirstRole(data, faction, "barracks");
        var factoryDef = SkirmishKit.FirstRole(data, faction, "factory");
        var barracks = barracksDef is null ? null : buildings.Alive.FirstOrDefault(b =>
            b.PlayerId == playerId && b.DefId == barracksDef.Id && b.IsComplete);
        var factory = factoryDef is null ? null : buildings.Alive.FirstOrDefault(b =>
            b.PlayerId == playerId && b.DefId == factoryDef.Id && b.IsComplete);
        if (sim.Production.Busy(playerId)) {
            return;
        }

        var harvesters = harvesterDef is null ? 1 : units.Alive.Count(u => u.PlayerId == playerId && u.DefId == harvesterDef.Id);
        if (harvesterDef is not null && factory is not null && harvesters == 0 && CanPay(economy, playerId, harvesterDef.Cost, faction)) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = factory.Id,
                DefId = harvesterDef.Id
            });
            return;
        }

        if (profile.UseTanks && tankDef is not null && factory is not null && CanPay(economy, playerId, tankDef.Cost, faction) && tick % 3 == 0) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = factory.Id,
                DefId = tankDef.Id
            });
            return;
        }

        if (infantryDef is not null && barracks is not null && CanPay(economy, playerId, infantryDef.Cost, faction)) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = barracks.Id,
                DefId = infantryDef.Id
            });
        }
    }

    private static void Attack(
        int playerId,
        int tick,
        AiProfile profile,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        CommandQueue queue,
        Simulation sim) {
        var prey = NearestHostile(playerId, units, buildings, sim);
        if (prey is null) {
            return;
        }

        var dest = prey.Value.dest;
        var target = prey.Value.id;
        var sent = 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId != playerId || data.Unit(unit.DefId).CanHarvest) {
                continue;
            }

            var shouldOrder = unit.Order == UnitOrder.Idle
                              || (profile.Retarget && unit.Order != UnitOrder.AttackMove && tick % 30 == 0);
            if (!shouldOrder) {
                continue;
            }

            queue.Enqueue(new GameCommand {
                Type = CommandType.Attack,
                PlayerId = playerId,
                TargetTick = tick,
                Source = unit.Id,
                Target = target,
                Destination = dest
            });
            sent++;
            if (sent >= profile.AttackWave) {
                break;
            }
        }
    }

    private static (EntityId id, FixedVector2 dest)? NearestHostile(int playerId, UnitStore units, BuildingStore buildings, Simulation sim) {
        EntityId best = EntityId.None;
        var bestD = long.MaxValue;
        var dest = default(FixedVector2);
        var origin = buildings.FindHq(playerId);
        var ox = origin?.TileX ?? 0;
        var oy = origin?.TileY ?? 0;
        foreach (var unit in units.Alive) {
            if (unit.PlayerId == playerId || sim.Allied(playerId, unit.PlayerId)) {
                continue;
            }

            var d = Dist(ox, oy, unit.Position.TileX, unit.Position.TileY);
            if (d < bestD) {
                bestD = d;
                best = unit.Id;
                dest = unit.Position;
            }
        }

        foreach (var building in buildings.Alive) {
            if (building.PlayerId == playerId || sim.Allied(playerId, building.PlayerId)) {
                continue;
            }

            var d = Dist(ox, oy, building.TileX, building.TileY);
            if (d < bestD) {
                bestD = d;
                best = building.Id;
                dest = FixedVector2.FromTile(building.TileX, building.TileY);
            }
        }

        return best.IsNone ? null : (best, dest);
    }

    private static IEnumerable<BuildingDef> Spine(DefinitionRegistry data, FactionId faction, bool useFactory) {
        var roles = useFactory
            ? new[] { "power", "economy", "barracks", "factory" }
            : new[] { "power", "economy", "barracks" };
        foreach (var role in roles) {
            foreach (var def in data.BuildingsFor(faction)) {
                if (string.Equals(def.Role, role, StringComparison.OrdinalIgnoreCase)) {
                    yield return def;
                }
            }
        }
    }

    private static bool Owns(BuildingStore buildings, int playerId, string defId) {
        return buildings.Alive.Any(b => b.PlayerId == playerId && string.Equals(b.DefId, defId, StringComparison.Ordinal));
    }

    private static bool CanPay(EconomySystem economy, int playerId, ResourceCost cost, FactionId faction) {
        if (faction == FactionId.UFO_Kethrani) {
            var ore = cost.Ore > 0 ? cost.Ore : cost.Credits;
            return economy.OreStock(playerId) >= ore
                   && economy.Water(playerId) >= cost.Water
                   && economy.Specimens(playerId) >= cost.Specimens
                   && economy.Geo(playerId) >= cost.Geo;
        }

        return economy.Credits(playerId) >= cost.Credits
               && economy.OreStock(playerId) >= cost.Ore;
    }

    private static long Dist(int ax, int ay, int bx, int by) {
        var dx = ax - bx;
        var dy = ay - by;
        return (long)dx * dx + (long)dy * dy;
    }

    private static AiProfile Profile(AiDifficulty difficulty) {
        return difficulty switch {
            AiDifficulty.CannonFodder => new AiProfile(40, 70, 4, false, false, 2, false),
            AiDifficulty.FreshMeat => new AiProfile(16, 50, 6, false, true, 3, false),
            AiDifficulty.Competent => new AiProfile(4, 32, 10, true, true, 5, false),
            AiDifficulty.Dangerous => new AiProfile(2, 22, 14, true, true, 8, true),
            AiDifficulty.Ruthless => new AiProfile(1, 16, 18, true, true, 10, true),
            AiDifficulty.Unhinged => new AiProfile(0, 10, 24, true, true, 14, true),
            AiDifficulty.ExtinctionEvent => new AiProfile(0, 6, 32, true, true, 20, true),
            _ => new AiProfile(4, 32, 10, true, true, 5, false)
        };
    }

    private readonly record struct AiProfile(
        int FirstActTick,
        int Cooldown,
        int MaxArmy,
        bool UseTanks,
        bool UseFactory,
        int AttackWave,
        bool Retarget);
}
