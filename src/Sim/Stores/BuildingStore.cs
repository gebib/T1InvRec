using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Stores;

/*
 * File: src/Sim/Stores/BuildingStore.cs
 *
 * Alive buildings + construction progress. HQ and barracks live here.
 */

/// <summary>Mutable runtime state for one building.</summary>
public sealed class BuildingState {
    public EntityId Id;
    public int PlayerId;
    public required string DefId;
    public int TileX;
    public int TileY;
    public int Hp;
    public int BuildRemaining;
    public string? ProductionDefId;
    public int ProductionRemaining;
    public int Cooldown;
    public int OverloadTicks;
    public int Footprint = 2;
    public int FootprintW = 2;
    public int FootprintH = 2;
    public bool Alive = true;
    public bool IsComplete => BuildRemaining <= 0;
}

/// <summary>Building entity storage.</summary>
public sealed class BuildingStore {
    private readonly Dictionary<int, BuildingState> _byId = new();
    private readonly List<BuildingState> _alive = [];
    private int _nextId = 100000;

    public IReadOnlyList<BuildingState> Alive => _alive;

    public BuildingState Create(int playerId, string defId, int tileX, int tileY, int hp, int buildRemaining, int footprint = 2, int footprintH = -1) {
        var w = Math.Max(1, footprint);
        var h = Math.Max(1, footprintH < 0 ? footprint : footprintH);
        var building = new BuildingState {
            Id = new EntityId(_nextId++),
            PlayerId = playerId,
            DefId = defId,
            TileX = tileX,
            TileY = tileY,
            Hp = hp,
            BuildRemaining = buildRemaining,
            Footprint = Math.Max(w, h),
            FootprintW = w,
            FootprintH = h
        };
        _byId[building.Id.Value] = building;
        _alive.Add(building);
        return building;
    }

    public BuildingState? Get(EntityId id) {
        return id.IsNone ? null : _byId.GetValueOrDefault(id.Value);
    }

    public void Kill(BuildingState building) {
        building.Alive = false;
        _alive.Remove(building);
    }

    public BuildingState? FindHq(int playerId) {
        foreach (var building in _alive) {
            if (building.PlayerId == playerId && building.IsComplete && T1InvRec.Data.Gameplay.SkirmishKit.IsHq(building.DefId)) {
                return building;
            }
        }

        return null;
    }

    public int CountFor(int playerId) {
        var n = 0;
        foreach (var building in _alive) {
            if (building.PlayerId == playerId) {
                n++;
            }
        }

        return n;
    }

    public bool Occupies(int tileX, int tileY, int footprint = 1) {
        foreach (var building in _alive) {
            var w = Math.Max(1, building.FootprintW);
            var h = Math.Max(1, building.FootprintH);
            if (tileX >= building.TileX && tileX < building.TileX + w
                && tileY >= building.TileY && tileY < building.TileY + h) {
                _ = footprint;
                return true;
            }
        }

        return false;
    }
}
