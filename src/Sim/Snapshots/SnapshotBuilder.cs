using T1InvRec.Data.Loading;
using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.FogOfWar;
using T1InvRec.Sim.Production;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Snapshots;

/// <summary>Builds a render-facing snapshot. Double-buffers unit/fog arrays so the live snapshot is not mutated.</summary>
public sealed class SnapshotBuilder {
    private int _flip;
    private readonly List<SnapshotUnit>[] _units = [new(256), new(256)];
    private readonly List<SnapshotBuilding>[] _buildings = [new(32), new(32)];
    private readonly int[][] _credits = [new int[8], new int[8]];
    private readonly int[][] _oreStock = [new int[8], new int[8]];
    private readonly int[][] _oil = [new int[8], new int[8]];
    private readonly int[][] _water = [new int[8], new int[8]];
    private readonly int[][] _geo = [new int[8], new int[8]];
    private readonly int[][] _specimens = [new int[8], new int[8]];
    private readonly int[][] _powerProvided = [new int[8], new int[8]];
    private readonly int[][] _powerRequired = [new int[8], new int[8]];
    private readonly bool[][] _radar = [new bool[8], new bool[8]];
    private readonly byte[]?[] _fog0 = new byte[2][];
    private readonly byte[]?[] _fog1 = new byte[2][];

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
        var slot = _flip;
        _flip ^= 1;
        var unitSnaps = _units[slot];
        unitSnaps.Clear();
        if (unitSnaps.Capacity < units.Alive.Count) {
            unitSnaps.Capacity = units.Alive.Count;
        }

        foreach (var unit in units.Alive) {
            var def = data.Unit(unit.DefId);
            unitSnaps.Add(new SnapshotUnit(
                unit.Id, unit.PlayerId, unit.DefId, unit.Position.X, unit.Position.Y, unit.Hp, def.MaxHp,
                unit.Cargo, unit.Facing, unit.Moving, VeterancySystem.Rank(unit.Xp), unit.FireFlash > 0, unit.WreckTicks > 0));
        }

        var buildingSnaps = _buildings[slot];
        buildingSnaps.Clear();
        if (buildingSnaps.Capacity < buildings.Alive.Count) {
            buildingSnaps.Capacity = buildings.Alive.Count;
        }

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

        var radar = _radar[slot];
        Array.Clear(radar);
        foreach (var building in buildings.Alive) {
            if (!building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            if (def.Role == "radar" && (uint)building.PlayerId < 8) {
                radar[building.PlayerId] = true;
            }
        }

        Fill(economy.Credits, _credits[slot]);
        Fill(economy.OreStock, _oreStock[slot]);
        Fill(economy.Oil, _oil[slot]);
        Fill(economy.Water, _water[slot]);
        Fill(economy.Geo, _geo[slot]);
        Fill(economy.Specimens, _specimens[slot]);
        Fill(power.Provided, _powerProvided[slot]);
        Fill(power.Required, _powerRequired[slot]);

        var fogNeed = fog.Width * fog.Height;
        _fog0[slot] = EnsureFog(_fog0[slot], fogNeed);
        _fog1[slot] = EnsureFog(_fog1[slot], fogNeed);
        fog.CopyTo(0, _fog0[slot]!);
        fog.CopyTo(1, _fog1[slot]!);

        return new SimSnapshot {
            Tick = tick,
            MapId = mapId,
            MapWidth = fog.Width,
            WinnerPlayerId = winner,
            Credits = _credits[slot],
            OreStock = _oreStock[slot],
            Oil = _oil[slot],
            Water = _water[slot],
            Geo = _geo[slot],
            Specimens = _specimens[slot],
            PowerProvided = _powerProvided[slot],
            PowerRequired = _powerRequired[slot],
            Units = unitSnaps,
            Buildings = buildingSnaps,
            Ore = ore,
            ReadyToPlace = readyToPlace,
            Production = queue,
            FogPlayer0 = _fog0[slot]!,
            FogPlayer1 = _fog1[slot]!,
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

    private static void Fill(Func<int, int> read, int[] dst) {
        for (var i = 0; i < 8; i++) {
            dst[i] = read(i);
        }
    }

    private static byte[] EnsureFog(byte[]? current, int need) {
        if (current is not null && current.Length >= need) {
            return current;
        }

        return new byte[need];
    }
}
