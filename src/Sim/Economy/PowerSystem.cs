using T1InvRec.Data.Loading;
using T1InvRec.Sim.Stores;

namespace T1InvRec.Sim.Economy;

/*
 * File: src/Sim/Economy/PowerSystem.cs
 *
 * Power generation vs draw. Low power pauses most production; power buildings keep building slowly.
 */

/// <summary>Power generation, consumption, and low-power penalties.</summary>
public sealed class PowerSystem {
    private readonly int[] _provided = new int[8];
    private readonly int[] _required = new int[8];

    public int Provided(int playerId) => _provided[playerId];
    public int Required(int playerId) => _required[playerId];
    public bool LowPower(int playerId) => _required[playerId] > _provided[playerId];

    public void Refresh(DefinitionRegistry data, BuildingStore buildings) {
        Array.Clear(_provided);
        Array.Clear(_required);
        foreach (var building in buildings.Alive) {
            if (!building.IsComplete) {
                continue;
            }

            var def = data.Building(building.DefId);
            _provided[building.PlayerId] += Math.Max(0, def.PowerProvided);
            _required[building.PlayerId] += Math.Max(0, def.PowerRequired);
        }
    }
}
