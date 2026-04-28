using T1InvRec.Data.Loading;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.FogOfWar;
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
        FogGrid fog) {
        var unitSnaps = new List<SnapshotUnit>(units.Alive.Count);
        foreach (var unit in units.Alive) {
            var def = data.Unit(unit.DefId);
            unitSnaps.Add(new SnapshotUnit(
                unit.Id, unit.PlayerId, unit.DefId, unit.Position.X, unit.Position.Y, unit.Hp, def.MaxHp,
                unit.Cargo, unit.Facing, unit.Moving, VeterancySystem.Rank(unit.Xp)));
        }

        var buildingSnaps = new List<SnapshotBuilding>(buildings.Alive.Count);
        foreach (var building in buildings.Alive) {
            var def = data.Building(building.DefId);
            buildingSnaps.Add(new SnapshotBuilding(
                building.Id, building.PlayerId, building.DefId, building.TileX, building.TileY,
                building.Hp, def.MaxHp, building.BuildRemaining, building.ProductionDefId, building.ProductionRemaining));
        }

        var ore = economy.Ore.Where(o => o.Remaining > 0)
            .Select(o => new SnapshotOre(o.TileX, o.TileY, o.Remaining, o.Kind))
            .ToList();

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
            FogPlayer0 = fog.Copy(0),
            FogPlayer1 = fog.Copy(1)
        };
    }
}
