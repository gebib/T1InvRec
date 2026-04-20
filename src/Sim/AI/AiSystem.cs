using T1InvRec.Data.Gameplay;
using T1InvRec.Data.Loading;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.AI;

/*
 * File: src/Sim/AI/AiSystem.cs
 *
 * Skirmish AI: barracks → factory → units, then attack-move the human HQ.
 */

/// <summary>Simple scripted opponent for skeletal skirmish.</summary>
public sealed class AiSystem {
    private int _cooldown;

    public void Tick(
        int playerId,
        int tick,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        CommandQueue queue) {
        if (_cooldown > 0) {
            _cooldown--;
            return;
        }

        _cooldown = 40 + tick % 20;
        var hq = buildings.FindHq(playerId);
        if (hq is null) {
            return;
        }

        var faction = data.Building(hq.DefId).Faction;
        var barracksDef = SkirmishKit.FirstRole(data, faction, "barracks");
        var factoryDef = SkirmishKit.FirstRole(data, faction, "factory");
        var infantryDef = SkirmishKit.FirstOf(data, faction, "infantry");
        var harvesterDef = SkirmishKit.FirstOf(data, faction, "harvester");
        var tankDef = SkirmishKit.FirstOf(data, faction, "vehicle");
        if (barracksDef is null || factoryDef is null) {
            return;
        }

        var barracks = buildings.Alive.FirstOrDefault(b => b.PlayerId == playerId && b.DefId == barracksDef.Id && b.IsComplete);
        if (barracks is null) {
            if (economy.Credits(playerId) >= barracksDef.CostCredits) {
                queue.Enqueue(new GameCommand {
                    Type = CommandType.PlaceBuilding,
                    PlayerId = playerId,
                    TargetTick = tick,
                    Source = hq.Id,
                    DefId = barracksDef.Id,
                    Destination = FixedVector2.FromTile(hq.TileX + 3, hq.TileY)
                });
            }

            return;
        }

        var factory = buildings.Alive.FirstOrDefault(b => b.PlayerId == playerId && b.DefId == factoryDef.Id && b.IsComplete);
        if (factory is null) {
            if (economy.Credits(playerId) >= factoryDef.CostCredits) {
                queue.Enqueue(new GameCommand {
                    Type = CommandType.PlaceBuilding,
                    PlayerId = playerId,
                    TargetTick = tick,
                    Source = hq.Id,
                    DefId = factoryDef.Id,
                    Destination = FixedVector2.FromTile(hq.TileX, hq.TileY + 3)
                });
            }

            return;
        }

        var harvesters = harvesterDef is null ? 1 : units.Alive.Count(u => u.PlayerId == playerId && u.DefId == harvesterDef.Id);
        if (harvesterDef is not null && harvesters == 0 && factory.ProductionDefId is null && economy.Credits(playerId) >= harvesterDef.CostCredits) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = factory.Id,
                DefId = harvesterDef.Id
            });
            return;
        }

        if (infantryDef is not null && barracks.ProductionDefId is null && economy.Credits(playerId) >= infantryDef.CostCredits) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = barracks.Id,
                DefId = infantryDef.Id
            });
        } else if (tankDef is not null && factory.ProductionDefId is null && economy.Credits(playerId) >= tankDef.CostCredits && tick % 2 == 0) {
            queue.Enqueue(new GameCommand {
                Type = CommandType.Produce,
                PlayerId = playerId,
                TargetTick = tick,
                Source = factory.Id,
                DefId = tankDef.Id
            });
        }

        var enemyHq = buildings.Alive.FirstOrDefault(b => b.PlayerId != playerId && SkirmishKit.IsHq(b.DefId));
        if (enemyHq is null) {
            return;
        }

        var dest = FixedVector2.FromTile(enemyHq.TileX, enemyHq.TileY);
        foreach (var unit in units.Alive) {
            if (unit.PlayerId != playerId || data.Unit(unit.DefId).CanHarvest) {
                continue;
            }

            if (unit.Order == UnitOrder.Idle) {
                queue.Enqueue(new GameCommand {
                    Type = CommandType.Attack,
                    PlayerId = playerId,
                    TargetTick = tick,
                    Source = unit.Id,
                    Target = enemyHq.Id,
                    Destination = dest
                });
            }
        }
    }
}
