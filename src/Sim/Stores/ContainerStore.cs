using T1InvRec.Sim.Core;

namespace T1InvRec.Sim.Stores;

/// <summary>Grounded ISO shipping container left after a truck is destroyed.</summary>
public sealed class ContainerState {
    public EntityId Id;
    public int TileX;
    public int TileY;
    public int OwnerPlayerId = -1;
    public string CargoKind = "supply";
    public bool Alive = true;
}

/// <summary>Loose containers waiting to be claimed and hook-lifted.</summary>
public sealed class ContainerStore {
    private readonly Dictionary<int, ContainerState> _byId = new();
    private readonly List<ContainerState> _alive = [];
    private int _nextId = 500000;

    public IReadOnlyList<ContainerState> Alive => _alive;

    public ContainerState Spawn(int tileX, int tileY, string cargoKind = "supply") {
        var box = new ContainerState {
            Id = new EntityId(_nextId++),
            TileX = tileX,
            TileY = tileY,
            CargoKind = cargoKind,
            OwnerPlayerId = -1
        };
        _byId[box.Id.Value] = box;
        _alive.Add(box);
        return box;
    }

    public ContainerState? Get(EntityId id) {
        return id.IsNone ? null : _byId.GetValueOrDefault(id.Value);
    }

    public ContainerState? At(int tileX, int tileY) {
        foreach (var box in _alive) {
            if (box.TileX == tileX && box.TileY == tileY) {
                return box;
            }
        }

        return null;
    }

    public void Remove(ContainerState box) {
        box.Alive = false;
        _alive.Remove(box);
    }
}
