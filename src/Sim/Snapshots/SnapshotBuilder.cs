using T1InvRec.Data.Loading;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.FogOfWar;
using T1InvRec.Sim.Production;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Snapshots;

/// <summary>Builds a render-facing snapshot.</summary>
public sealed class SnapshotBuilder {
    public SimSnapshot Build(
        int tick,
        string mapId,
        int winner,
        DefinitionRegistry data,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        PowerSystem power,
        IReadOnlyList<string?> readyToPlace,
        FogGrid fog,
        ProductionBook orders,
        ContainerStore? containers = null,
        BridgeStore? bridges = null,
        SuperweaponWorld? superweapons = null) {
        var unitSnaps = new List<SnapshotUnit>(units.Alive.Count);
        foreach (var unit in units.Alive) {
            var def = data.Unit(unit.DefId);
            unitSnaps.Add(new SnapshotUnit(
                unit.Id, unit.PlayerId, unit.DefId, unit.Position.X, unit.Position.Y, unit.Hp, def.MaxHp,
                unit.Cargo, unit.Facing, unit.Moving, VeterancySystem.Rank(unit.Xp), unit.FireFlash > 0, unit.WreckTicks > 0));
        }

        var buildingSnaps = new List<SnapshotBuilding>(buildings.Alive.Count);
        foreach (var building in buildings.Alive) {
            var def = data.Building(building.DefId);
            buildingSnaps.Add(new SnapshotBuilding(
                building.Id, building.PlayerId, building.DefId, building.TileX, building.TileY,
                building.Hp, def.MaxHp, building.BuildRemaining, building.ProductionDefId, building.ProductionRemaining,
                building.FootprintW, building.FootprintH, building.Cooldown, building.OverloadTicks));
        }

        var ore = economy.Ore.Where(o => o.Remaining > 0)
            .Select(o => new SnapshotOre(o.TileX, o.TileY, o.Remaining, o.Kind))
            .ToList();

        var queue = new List<SnapshotQueueJob>();
        for (var p = 0; p < 8; p++) {
            foreach (var job in orders.Jobs(p)) {
                queue.Add(new SnapshotQueueJob(p, job.DefId, job.Remaining, job.Total, job.Standby, job.Ready, job.IsBuilding));
            }
        }

        var radar = new bool[8];
        foreach (var building in buildings.Alive) {
            if (!building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (def.Role == "radar" && (uint)building.PlayerId < 8) {
                radar[building.PlayerId] = true;
            }
        }

        return new SimSnapshot {
            Tick = tick,
            MapId = mapId,
            MapWidth = fog.Width,
            WinnerPlayerId = winner,
            Credits = Enumerable.Range(0, 8).Select(economy.Credits).ToArray(),
            OreStock = Enumerable.Range(0, 8).Select(economy.OreStock).ToArray(),
            Oil = Enumerable.Range(0, 8).Select(economy.Oil).ToArray(),
            Water = Enumerable.Range(0, 8).Select(economy.Water).ToArray(),
            Geo = Enumerable.Range(0, 8).Select(economy.Geo).ToArray(),
            Specimens = Enumerable.Range(0, 8).Select(economy.Specimens).ToArray(),
            PowerProvided = Enumerable.Range(0, 8).Select(power.Provided).ToArray(),
            PowerRequired = Enumerable.Range(0, 8).Select(power.Required).ToArray(),
            Units = unitSnaps,
            Buildings = buildingSnaps,
            Ore = ore,
            ReadyToPlace = readyToPlace,
            Production = queue,
            FogPlayer0 = fog.Copy(0),
            FogPlayer1 = fog.Copy(1),
            Containers = containers is null
                ? []
                : containers.Alive.Select(c => new SnapshotContainer(c.TileX, c.TileY, c.OwnerPlayerId)).ToList(),
            Bridges = bridges is null
                ? []
                : bridges.All.Select(b => new SnapshotBridge(b.TileX, b.TileY, b.Hp, b.MaxHp)).ToList(),
            SuperweaponBolts = superweapons is null
                ? []
                : superweapons.Bolts.Select(b => new SnapshotSwBolt(b.Kind, b.PlayerId, b.Position.X, b.Position.Y, b.Size)).ToList(),
            ClearedTrees = superweapons is null ? [] : superweapons.ClearedTrees.ToList(),
            HasRadar = radar
        };
    }
}
