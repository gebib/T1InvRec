using T1InvRec.Sim.Combat;
using T1InvRec.Sim.Economy;
using T1InvRec.Sim.Production;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Core;

/*
 * File: src/Sim/Core/StateChecksum.cs
 *
 * Integer FNV-1a fingerprint of tick + entities. Used by lockstep and replay tests.
 */

/// <summary>Deterministic hash snapshot of simulation state.</summary>
public readonly struct StateChecksum {
    public StateChecksum(int tick, int hash) {
        Tick = tick;
        Hash = hash;
    }

    public int Tick { get; }
    public int Hash { get; }

    public static StateChecksum Compute(
        int tick,
        int winner,
        uint rngState,
        UnitStore units,
        BuildingStore buildings,
        EconomySystem economy,
        ProductionBook? orders = null,
        ContainerStore? containers = null,
        BridgeStore? bridges = null,
        SuperweaponWorld? superweapons = null,
        TacticalMarkStore? marks = null) {
        unchecked {
            var h = 2166136261u;
            Mix(ref h, (uint)tick);
            Mix(ref h, (uint)winner);
            Mix(ref h, rngState);
            Mix(ref h, (uint)economy.Credits(0));
            Mix(ref h, (uint)economy.Credits(1));
            foreach (var unit in units.Alive) {
                Mix(ref h, (uint)unit.Id.Value);
                Mix(ref h, (uint)unit.PlayerId);
                Mix(ref h, (uint)unit.Position.X);
                Mix(ref h, (uint)unit.Position.Y);
                Mix(ref h, (uint)unit.Hp);
                Mix(ref h, (uint)unit.Cargo);
                Mix(ref h, (uint)unit.WreckTicks);
            }

            foreach (var building in buildings.Alive) {
                Mix(ref h, (uint)building.Id.Value);
                Mix(ref h, (uint)building.PlayerId);
                Mix(ref h, (uint)building.TileX);
                Mix(ref h, (uint)building.TileY);
                Mix(ref h, (uint)building.Hp);
                Mix(ref h, (uint)building.BuildRemaining);
                Mix(ref h, (uint)building.Cooldown);
                Mix(ref h, (uint)building.OverloadTicks);
            }

            foreach (var ore in economy.Ore) {
                Mix(ref h, (uint)ore.TileX);
                Mix(ref h, (uint)ore.TileY);
                Mix(ref h, (uint)ore.Remaining);
            }

            orders?.MixChecksum(ref h);

            if (containers is not null) {
                foreach (var box in containers.Alive) {
                    Mix(ref h, (uint)box.Id.Value);
                    Mix(ref h, (uint)box.TileX);
                    Mix(ref h, (uint)box.TileY);
                    Mix(ref h, (uint)(box.OwnerPlayerId + 1));
                }
            }

            if (bridges is not null) {
                foreach (var bridge in bridges.All) {
                    Mix(ref h, (uint)bridge.TileX);
                    Mix(ref h, (uint)bridge.TileY);
                    Mix(ref h, (uint)bridge.Hp);
                }
            }

            superweapons?.MixChecksum(ref h);

            if (marks is not null) {
                foreach (var mark in marks.Alive) {
                    Mix(ref h, (uint)mark.Id.Value);
                    Mix(ref h, (uint)mark.PlayerId);
                    Mix(ref h, (uint)mark.TileX);
                    Mix(ref h, (uint)mark.TileY);
                    Mix(ref h, (uint)mark.Kind);
                    Mix(ref h, (uint)mark.Remaining);
                    foreach (var c in mark.Note) {
                        Mix(ref h, c);
                    }
                }
            }

            return new StateChecksum(tick, (int)h);
        }
    }

    private static void Mix(ref uint h, uint v) {
        h ^= v;
        h *= 16777619u;
    }
}
