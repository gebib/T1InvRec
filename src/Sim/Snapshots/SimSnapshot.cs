using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Snapshots;

/*
 * File: src/Sim/Snapshots/SimSnapshot.cs
 *
 * Read-only frame for Client/Render. No MonoGame types.
 */

public readonly struct SnapshotUnit {
    public SnapshotUnit(EntityId id, int playerId, string defId, int x, int y, int hp, int maxHp, int cargo, int facing, bool moving, int rank = 0, bool firing = false, bool wrecking = false) {
        Id = id;
        PlayerId = playerId;
        DefId = defId;
        X = x;
        Y = y;
        Hp = hp;
        MaxHp = maxHp;
        Cargo = cargo;
        Facing = facing;
        Moving = moving;
        Rank = rank;
        Firing = firing;
        Wrecking = wrecking;
    }

    public EntityId Id { get; }
    public int PlayerId { get; }
    public string DefId { get; }
    public int X { get; }
    public int Y { get; }
    public int Hp { get; }
    public int MaxHp { get; }
    public int Cargo { get; }
    public int Facing { get; }
    public bool Moving { get; }
    /// <summary>0 regular, 1 veteran, 2 elite, 3 heroic.</summary>
    public int Rank { get; }
    public bool Firing { get; }
    public bool Wrecking { get; }

    public SnapshotUnit WithXY(int x, int y) {
        return new SnapshotUnit(Id, PlayerId, DefId, x, y, Hp, MaxHp, Cargo, Facing, Moving, Rank, Firing, Wrecking);
    }
}

public readonly struct SnapshotBuilding {
    public SnapshotBuilding(
        EntityId id,
        int playerId,
        string defId,
        int tileX,
        int tileY,
        int hp,
        int maxHp,
        int buildRemaining,
        string? producing,
        int productionRemaining,
        int footprintW = 2,
        int footprintH = 2,
        int cooldown = 0,
        int overloadTicks = 0) {
        Id = id;
        PlayerId = playerId;
        DefId = defId;
        TileX = tileX;
        TileY = tileY;
        Hp = hp;
        MaxHp = maxHp;
        BuildRemaining = buildRemaining;
        Producing = producing;
        ProductionRemaining = productionRemaining;
        FootprintW = Math.Max(1, footprintW);
        FootprintH = Math.Max(1, footprintH);
        Cooldown = cooldown;
        OverloadTicks = overloadTicks;
    }

    public EntityId Id { get; }
    public int PlayerId { get; }
    public string DefId { get; }
    public int TileX { get; }
    public int TileY { get; }
    public int Hp { get; }
    public int MaxHp { get; }
    public int BuildRemaining { get; }
    public string? Producing { get; }
    public int ProductionRemaining { get; }
    public int FootprintW { get; }
    public int FootprintH { get; }
    public int Cooldown { get; }
    public int OverloadTicks { get; }
}

public readonly struct SnapshotOre {
    public SnapshotOre(int tileX, int tileY, int remaining, string kind = "ore") {
        TileX = tileX;
        TileY = tileY;
        Remaining = remaining;
        Kind = kind;
    }

    public int TileX { get; }
    public int TileY { get; }
    public int Remaining { get; }
    public string Kind { get; }
}

public readonly struct SnapshotQueueJob {
    public SnapshotQueueJob(int playerId, string defId, int remaining, int total, bool standby, bool ready, bool isBuilding) {
        PlayerId = playerId;
        DefId = defId;
        Remaining = remaining;
        Total = total;
        Standby = standby;
        Ready = ready;
        IsBuilding = isBuilding;
    }

    public int PlayerId { get; }
    public string DefId { get; }
    public int Remaining { get; }
    public int Total { get; }
    public bool Standby { get; }
    public bool Ready { get; }
    public bool IsBuilding { get; }
}

public readonly struct SnapshotContainer {
    public SnapshotContainer(int tileX, int tileY, int ownerPlayerId) {
        TileX = tileX;
        TileY = tileY;
        OwnerPlayerId = ownerPlayerId;
    }

    public int TileX { get; }
    public int TileY { get; }
    public int OwnerPlayerId { get; }
}

public readonly struct SnapshotBridge {
    public SnapshotBridge(int tileX, int tileY, int hp, int maxHp) {
        TileX = tileX;
        TileY = tileY;
        Hp = hp;
        MaxHp = maxHp;
    }

    public int TileX { get; }
    public int TileY { get; }
    public int Hp { get; }
    public int MaxHp { get; }
    public bool Intact => Hp > 0;
}

public readonly struct SnapshotSwBolt {
    public SnapshotSwBolt(string kind, int playerId, int x, int y, int size) {
        Kind = kind;
        PlayerId = playerId;
        X = x;
        Y = y;
        Size = size;
    }

    public string Kind { get; }
    public int PlayerId { get; }
    public int X { get; }
    public int Y { get; }
    public int Size { get; }
}

public readonly struct SnapshotTacticalMark {
    public SnapshotTacticalMark(EntityId id, int playerId, FactionId faction, int tileX, int tileY, TacticalMarkKind kind, int hp, int maxHp, string note) {
        Id = id;
        PlayerId = playerId;
        Faction = faction;
        TileX = tileX;
        TileY = tileY;
        Kind = kind;
        Hp = hp;
        MaxHp = maxHp;
        Note = note ?? "";
    }

    public EntityId Id { get; }
    public int PlayerId { get; }
    public FactionId Faction { get; }
    public int TileX { get; }
    public int TileY { get; }
    public TacticalMarkKind Kind { get; }
    public int Hp { get; }
    public int MaxHp { get; }
    public string Note { get; }
}

/// <summary>Immutable-enough view of sim state after a tick.</summary>
public sealed class SimSnapshot {
    public int Tick { get; init; }
    public required string MapId { get; init; }
    public int MapWidth { get; init; }
    public int WinnerPlayerId { get; init; } = -1;
    public IReadOnlyList<int> Credits { get; init; } = [];
    public IReadOnlyList<int> OreStock { get; init; } = [];
    public IReadOnlyList<int> Oil { get; init; } = [];
    public IReadOnlyList<int> Water { get; init; } = [];
    public IReadOnlyList<int> Geo { get; init; } = [];
    public IReadOnlyList<int> Specimens { get; init; } = [];
    public IReadOnlyList<int> PowerProvided { get; init; } = [];
    public IReadOnlyList<int> PowerRequired { get; init; } = [];
    public IReadOnlyList<SnapshotUnit> Units { get; init; } = [];
    public IReadOnlyList<SnapshotBuilding> Buildings { get; init; } = [];
    public IReadOnlyList<SnapshotOre> Ore { get; init; } = [];
    public IReadOnlyList<SnapshotContainer> Containers { get; init; } = [];
    public IReadOnlyList<SnapshotBridge> Bridges { get; init; } = [];
    public IReadOnlyList<SnapshotSwBolt> SuperweaponBolts { get; init; } = [];
    public IReadOnlyList<SnapshotTacticalMark> Marks { get; init; } = [];
    public IReadOnlyList<(int X, int Y)> ClearedTrees { get; init; } = [];
    public IReadOnlyList<bool> HasRadar { get; init; } = [];
    public IReadOnlyList<string?> ReadyToPlace { get; init; } = [];
    public IReadOnlyList<SnapshotQueueJob> Production { get; init; } = [];
    public byte[] FogPlayer0 { get; init; } = [];
    public byte[] FogPlayer1 { get; init; } = [];
    public SnapshotSpatial? Spatial { get; init; }

    public bool IsFogVisible(int localPlayer, int tileX, int tileY, int mapWidth) {
        var fog = localPlayer == 0 ? FogPlayer0 : FogPlayer1;
        if (fog.Length == 0 || mapWidth <= 0) {
            return true;
        }

        var i = tileY * mapWidth + tileX;
        return (uint)i < (uint)fog.Length && fog[i] != 0;
    }

    /// <summary>Same tick metadata with a different unit list (render interpolation).</summary>
    public SimSnapshot WithUnits(IReadOnlyList<SnapshotUnit> units) {
        return new SimSnapshot {
            Tick = Tick,
            MapId = MapId,
            MapWidth = MapWidth,
            WinnerPlayerId = WinnerPlayerId,
            Credits = Credits,
            OreStock = OreStock,
            Oil = Oil,
            Water = Water,
            Geo = Geo,
            Specimens = Specimens,
            PowerProvided = PowerProvided,
            PowerRequired = PowerRequired,
            Units = units,
            Buildings = Buildings,
            Ore = Ore,
            Containers = Containers,
            Bridges = Bridges,
            SuperweaponBolts = SuperweaponBolts,
            Marks = Marks,
            ClearedTrees = ClearedTrees,
            HasRadar = HasRadar,
            ReadyToPlace = ReadyToPlace,
            Production = Production,
            FogPlayer0 = FogPlayer0,
            FogPlayer1 = FogPlayer1,
            Spatial = Spatial
        };
    }
}
