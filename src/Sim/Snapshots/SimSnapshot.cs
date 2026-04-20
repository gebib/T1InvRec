using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Snapshots;

/*
 * File: src/Sim/Snapshots/SimSnapshot.cs
 *
 * Read-only frame for Client/Render. No MonoGame types.
 */

public readonly struct SnapshotUnit {
    public SnapshotUnit(EntityId id, int playerId, string defId, int x, int y, int hp, int maxHp, int cargo, int facing, bool moving) {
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
}

public readonly struct SnapshotBuilding {
    public SnapshotBuilding(EntityId id, int playerId, string defId, int tileX, int tileY, int hp, int maxHp, int buildRemaining, string? producing, int productionRemaining) {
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
}

public readonly struct SnapshotOre {
    public SnapshotOre(int tileX, int tileY, int remaining) {
        TileX = tileX;
        TileY = tileY;
        Remaining = remaining;
    }

    public int TileX { get; }
    public int TileY { get; }
    public int Remaining { get; }
}

/// <summary>Immutable-enough view of sim state after a tick.</summary>
public sealed class SimSnapshot {
    public int Tick { get; init; }
    public required string MapId { get; init; }
    public int MapWidth { get; init; }
    public int WinnerPlayerId { get; init; } = -1;
    public IReadOnlyList<int> Credits { get; init; } = [];
    public IReadOnlyList<SnapshotUnit> Units { get; init; } = [];
    public IReadOnlyList<SnapshotBuilding> Buildings { get; init; } = [];
    public IReadOnlyList<SnapshotOre> Ore { get; init; } = [];
    public IReadOnlyList<string?> ReadyToPlace { get; init; } = [];
    public byte[] FogPlayer0 { get; init; } = [];
    public byte[] FogPlayer1 { get; init; } = [];

    public bool IsFogVisible(int localPlayer, int tileX, int tileY, int mapWidth) {
        var fog = localPlayer == 0 ? FogPlayer0 : FogPlayer1;
        if (fog.Length == 0 || mapWidth <= 0) {
            return true;
        }

        var i = tileY * mapWidth + tileX;
        return (uint)i < (uint)fog.Length && fog[i] != 0;
    }
}
