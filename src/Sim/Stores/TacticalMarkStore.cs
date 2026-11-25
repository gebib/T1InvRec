using T1InvRec.Data.Enums;
using T1InvRec.Data.Gameplay;
using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Stores;

/// <summary>Planted tactical bookmark. Self-destructs when Remaining hits 0.</summary>
public sealed class TacticalMarkState {
    public EntityId Id;
    public int PlayerId;
    public FactionId Faction = FactionId.NAAF;
    public int TileX;
    public int TileY;
    public TacticalMarkKind Kind = TacticalMarkKind.Danger;
    public string Note = "";
    public int Remaining = TacticalMarkRules.LifeTicks;
    public int MaxHp = TacticalMarkRules.LifeTicks;
    public bool Alive = true;
}

/// <summary>Living flags. Max <see cref="TacticalMarkRules.MaxPerPlayer"/> per owner.</summary>
public sealed class TacticalMarkStore {
    private readonly Dictionary<int, TacticalMarkState> _byId = new();
    private readonly List<TacticalMarkState> _alive = [];
    private int _nextId = 600000;

    public IReadOnlyList<TacticalMarkState> Alive => _alive;

    public TacticalMarkState Spawn(int playerId, FactionId faction, int tileX, int tileY, TacticalMarkKind kind, string note) {
        var mark = new TacticalMarkState {
            Id = new EntityId(_nextId++),
            PlayerId = playerId,
            Faction = faction,
            TileX = tileX,
            TileY = tileY,
            Kind = kind,
            Note = note ?? "",
            Remaining = TacticalMarkRules.LifeTicks,
            MaxHp = TacticalMarkRules.LifeTicks
        };
        _byId[mark.Id.Value] = mark;
        _alive.Add(mark);
        return mark;
    }

    public TacticalMarkState? Get(EntityId id) {
        return id.IsNone ? null : _byId.GetValueOrDefault(id.Value);
    }

    public TacticalMarkState? At(int tileX, int tileY) {
        foreach (var mark in _alive) {
            if (mark.TileX == tileX && mark.TileY == tileY) {
                return mark;
            }
        }

        return null;
    }

    public int CountFor(int playerId) {
        var n = 0;
        foreach (var mark in _alive) {
            if (mark.PlayerId == playerId) {
                n++;
            }
        }

        return n;
    }

    public void Remove(TacticalMarkState mark) {
        mark.Alive = false;
        _byId.Remove(mark.Id.Value);
        _alive.Remove(mark);
    }
}
