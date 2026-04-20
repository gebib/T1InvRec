using T1InvRec.Data.Loading;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.FogOfWar;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Snapshots;

/*
 * File: src/Sim/Snapshots/SnapshotBuilder.cs
 *
 * Copies stores into a SimSnapshot for the client renderer/HUD.
 */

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
        IReadOnlyList<string?> readyToPlace,
        FogGrid fog) {
        var unitSnaps = new List<SnapshotUnit>(units.Alive.Count);
        foreach (var unit in units.Alive) {
            var def = data.Unit(unit.DefId);
            unitSnaps.Add(new SnapshotUnit(unit.Id, unit.PlayerId, unit.DefId, unit.Position.X, unit.Position.Y, unit.Hp, def.MaxHp, unit.Cargo, unit.Facing, unit.Moving));
        }

        var buildingSnaps = new List<SnapshotBuilding>(buildings.Alive.Count);
        foreach (var building in buildings.Alive) {
            var def = data.Building(building.DefId);
            buildingSnaps.Add(new SnapshotBuilding(
                building.Id, building.PlayerId, building.DefId, building.TileX, building.TileY,
                building.Hp, def.MaxHp, building.BuildRemaining, building.ProductionDefId, building.ProductionRemaining));
        }

        var ore = economy.Ore.Where(o => o.Remaining > 0)
            .Select(o => new SnapshotOre(o.TileX, o.TileY, o.Remaining))
            .ToList();

        return new SimSnapshot {
            Tick = tick,
            MapId = mapId,
            MapWidth = fog.Width,
            WinnerPlayerId = winner,
            Credits = Enumerable.Range(0, 8).Select(economy.Credits).ToArray(),
            Units = unitSnaps,
            Buildings = buildingSnaps,
            Ore = ore,
            ReadyToPlace = readyToPlace,
            FogPlayer0 = fog.Copy(0),
            FogPlayer1 = fog.Copy(1)
        };
    }
}
